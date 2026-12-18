"use client";

import { useQueryClient } from "@tanstack/react-query";
import { useEffect, useEffectEvent, useRef, useState } from "react";

import { channelKeys } from "@/entities/channel";
import { studioVideoKeys, studioVideoPath, type VideoFields } from "@/entities/video/studio";
import { api, ApiError } from "@/shared/api/http";

import { putPart, PartTransferError } from "../api/put-part";
import { uploadApi, uploadListOptions, type UploadSession } from "../api/upload-api";
import { validateVideoHeader, videoContentType, videoFingerprint } from "./file";
import { getPartSize, isUploadActive, remainingParts, uploadMultipart } from "./multipart";
import { buildCreateUploadPayload, type UploadContentType } from "./upload-payload";
import { readSavedUploads, removeSavedUpload, writeSavedUpload, type SavedUpload } from "./upload-storage";

type Phase = "idle" | "checking" | "creating" | "restoring" | "saving" | "uploading" |
  "paused" | "file-required" | "completing" | "completed" | "cancelling" | "cancelled" | "expired" | "error";

const busyPhases: ReadonlySet<Phase> = new Set([
  "checking", "creating", "restoring", "saving", "uploading", "completing", "cancelling",
]);

interface UploadView {
  phase: Phase;
  session: UploadSession | null;
  sent: number;
  error: string | null;
  recoveryLimited: boolean;
  pendingCancelId: string | null;
}

const initialView: UploadView = { phase: "idle", session: null, sent: 0, error: null, recoveryLimited: false, pendingCancelId: null };

function describeError(error: unknown) {
  if (error instanceof PartTransferError) return error.message;
  if (error instanceof ApiError) {
    return error.status === 503
      ? "Хранилище временно недоступно. Повторите попытку позже."
      : error.status >= 500 ? "Не удалось выполнить загрузку. Повторите попытку." : error.message;
  }
  return error instanceof Error ? error.message : "Не удалось выполнить загрузку.";
}

function isRetryable(error: unknown) {
  return (error instanceof PartTransferError || error instanceof ApiError) &&
    ([0, 403, 408, 409, 429].includes(error.status) || error.status >= 500);
}

async function lockSession(id: string, operation: () => Promise<void>) {
  if (!navigator.locks) return operation();

  await navigator.locks.request(`veyra-upload-${id}`, { ifAvailable: true }, async (lock) => {
    if (!lock) throw new Error("Эта загрузка уже выполняется в другой вкладке.");
    await operation();
  });
}

export function useStudioUpload(userId: string) {
  const client = useQueryClient();
  const [view, setView] = useState(initialView);
  const current = useRef(initialView);
  const source = useRef<File | null>(null);
  const record = useRef<SavedUpload | null>(null);
  const running = useRef<{ controller: AbortController; task: Promise<void> } | null>(null);

  function patch(changes: Partial<UploadView>) {
    current.current = { ...current.current, ...changes };
    setView(current.current);
  }

  function run(action: (signal: AbortSignal) => Promise<void>) {
    if (running.current) return;
    const controller = new AbortController();
    const task = Promise.resolve().then(() => action(controller.signal)).catch((error: unknown) => {
      if (controller.signal.aborted) {
        if (current.current.phase !== "cancelling") patch({ phase: "paused", error: null });
      } else {
        patch({ phase: "error", error: describeError(error) });
      }
    }).finally(() => {
      if (running.current?.controller === controller) running.current = null;
    });
    running.current = { controller, task };
  }

  function refreshLists() {
    void client.invalidateQueries({ queryKey: uploadListOptions(userId).queryKey });
    void client.invalidateQueries({ queryKey: studioVideoKeys.lists(userId) });
    void client.invalidateQueries({ queryKey: channelKeys.stats(userId) });
  }

  async function saveRecord(value: SavedUpload) {
    record.current = value;
    try {
      await writeSavedUpload(value);
    } catch {
      patch({ recoveryLimited: true });
      if (value.file) {
        const { file: _file, ...metadata } = value;
        record.current = metadata;
        await writeSavedUpload(metadata).catch(() => undefined);
      }
    }
  }

  function finish(session: UploadSession) {
    if (isUploadActive(session.status)) return false;

    const phase = session.status === "Completed" ? "completed" :
      session.status === "Cancelled" ? "cancelled" : session.status === "Expired" ? "expired" : "error";
    patch({
      session, phase, pendingCancelId: null,
      sent: phase === "completed" ? session.fileSize : current.current.sent,
      error: phase === "error" ? "Сервер завершил эту сессию с ошибкой. Начните новую загрузку." : null,
    });
    source.current = null;
    record.current = null;
    void removeSavedUpload(userId, session.id).catch(() => undefined);
    refreshLists();
    return true;
  }

  async function getSession(id: string, signal: AbortSignal) {
    try {
      return await uploadApi.state(id, signal);
    } catch (error) {
      if (!signal.aborted && error instanceof ApiError && error.status === 404) {
        void removeSavedUpload(userId, id).catch(() => undefined);
        record.current = null;
        source.current = null;
        patch({ session: null, pendingCancelId: null });
        refreshLists();
        throw new Error("Эта сессия больше недоступна. Начните новую загрузку.");
      }
      throw error;
    }
  }

  async function restore(id: string, signal: AbortSignal, selected: File | null, trusted = false, automatic = false) {
    await lockSession(id, async () => {
      signal.throwIfAborted();
      patch({ phase: "restoring", error: null });
      const stored = record.current?.id === id ? record.current :
        await readSavedUploads(userId).then((entries) => entries.find((entry) => entry.id === id) ?? null).catch(() => null);
      record.current = stored;

      const session = await getSession(id, signal);
      patch({ session });
      if (finish(session)) return;
      const missing = session.status === "Completing" ? [] : remainingParts(session);
      patch({ sent: missing.length
        ? session.fileSize - missing.reduce((bytes, number) => bytes + getPartSize(session, number), 0)
        : session.fileSize });

      if (automatic && stored?.paused && missing.length) {
        patch({ phase: "paused" });
        return;
      }

      const file = selected ?? source.current ?? stored?.file ?? null;
      if (missing.length && !file) {
        patch({ phase: "file-required" });
        return;
      }

      if (missing.length && file && !trusted) {
        patch({ phase: "checking" });
        if (file.name !== session.fileName || file.size !== session.fileSize || videoContentType(file) !== session.contentType) {
          throw new Error("Выберите исходный файл с тем же именем, размером и форматом.");
        }

        if (!stored?.fingerprint && session.uploadedParts.length) {
          throw new Error("Нет контрольной суммы исходника для этой сессии. Отмените её и начните новую загрузку.");
        }

        if (stored?.fingerprint) {
          if (await videoFingerprint(file, signal) !== stored.fingerprint) {
            throw new Error("Содержимое файла отличается от исходного видео.");
          }
        } else {
          await validateVideoHeader(file, session.contentType);
          await saveRecord({ userId, id, fingerprint: await videoFingerprint(file, signal), updatedAt: Date.now() });
        }
      }

      signal.throwIfAborted();
      if (file) source.current = file;
      if (record.current?.paused) await saveRecord({ ...record.current, paused: false });

      const pendingMetadata = record.current?.metadata;
      if (pendingMetadata && session.status !== "Completing") {
        patch({ phase: "saving" });
        await api.put(studioVideoPath(session.videoId), pendingMetadata, { signal, timeout: 30_000 });
        if (record.current) await saveRecord({ ...record.current, metadata: undefined });
      }

      const result = await uploadMultipart({
        initial: session,
        file,
        signal,
        getState: () => getSession(id, signal),
        getUrls: (parts) => uploadApi.urls(id, parts, signal),
        send: (url, part, progress) => putPart(url, part, signal, progress),
        complete: () => uploadApi.complete(id),
        retryable: isRetryable,
        onSession: (value) => patch({ session: value }),
        onProgress: (sent) => patch({ sent }),
        onPhase: (phase) => patch({ phase }),
      });

      if (!finish(result)) {
        patch({ phase: "paused", error: "Сервер ещё не подтвердил загрузку. Повторите попытку." });
      }
    });
  }

  async function performCancel(id: string, signal: AbortSignal) {
    await lockSession(id, async () => {
      signal.throwIfAborted();
      const saved = record.current?.id === id ? record.current : { userId, id, updatedAt: Date.now() };
      await saveRecord({ ...saved, updatedAt: Date.now(), cancelPending: true });
      patch({ pendingCancelId: id });

      try {
        await uploadApi.cancel(id);
        patch({ phase: "cancelled", session: null, sent: 0, pendingCancelId: null });
        record.current = null;
        source.current = null;
        void removeSavedUpload(userId, id).catch(() => undefined);
      } catch (error) {
        const state = await getSession(id, signal);
        if (state.status === "Cancelled") {
          patch({ session: state });
          throw new Error("Сессия остановлена, но хранилище не подтвердило очистку. Повторите отмену.");
        }
        if (!finish(state)) throw error;
      } finally {
        refreshLists();
      }
    });
  }

  const autoRestore = useEffectEvent((saved: SavedUpload) => {
    if (!running.current && current.current.phase === "idle") {
      record.current = saved;
      if (saved.cancelPending) {
        patch({ phase: "cancelling" });
        run((signal) => performCancel(saved.id, signal));
      } else {
        run((signal) => restore(saved.id, signal, saved.file ?? null, false, true));
      }
    }
  });

  useEffect(() => {
    let active = true;
    void readSavedUploads(userId).then((entries) => {
      const latest = entries.sort((a, b) => b.updatedAt - a.updatedAt)[0];
      if (active && latest) autoRestore(latest);
    }).catch(() => {
      if (active) setView((state) => ({ ...state, recoveryLimited: true }));
    });

    return () => {
      active = false;
      running.current?.controller.abort();
    };
  }, [userId]);

  function start(file: File, metadata: VideoFields, contentType: UploadContentType = "Video") {
    if (current.current.session && isUploadActive(current.current.session.status)) return;
    run(async (signal) => {
      patch({ ...initialView, phase: "checking" });
      const mimeType = videoContentType(file);
      await validateVideoHeader(file, mimeType);
      const fingerprint = await videoFingerprint(file, signal);
      signal.throwIfAborted();
      patch({ phase: "creating" });

      let session: UploadSession;
      try {
        session = await uploadApi.create(buildCreateUploadPayload({
          title: metadata.title,
          categoryId: metadata.categoryId,
          visibility: metadata.visibility,
          fileName: file.name,
          fileSize: file.size,
          mimeType,
          contentType,
        }));
      } catch (error) {
        refreshLists();
        if (error instanceof ApiError && (error.status === 0 || error.status >= 500)) {
          throw new Error("Не удалось подтвердить создание сессии. Проверьте незавершённые загрузки ниже перед повтором.");
        }
        throw error;
      }

      const saved = { userId, id: session.id, fingerprint, metadata, updatedAt: Date.now() };
      await saveRecord(saved);
      // Limit persistent copies of large media; the fingerprint still survives if the user reselects it.
      if (file.size <= 64 * 1024 ** 2) {
        await saveRecord({ ...saved, file });
      }

      refreshLists();
      signal.throwIfAborted();
      source.current = file;
      patch({ session });
      await restore(session.id, signal, file, true);
    });
  }

  function resume(id: string, file: File | null = null) {
    run((signal) => {
      if (current.current.session?.id !== id) {
        source.current = null;
        patch({ session: null, sent: 0 });
      }
      return restore(id, signal, file);
    });
  }

  function pause() {
    if (current.current.phase !== "uploading") return;
    if (record.current) void saveRecord({ ...record.current, updatedAt: Date.now(), paused: true });
    running.current?.controller.abort();
  }

  function cancel(id: string) {
    if (current.current.phase === "cancelling") return;
    const previous = running.current;
    patch({ phase: "cancelling", error: null });
    previous?.controller.abort();
    void (async () => {
      await previous?.task;
      run((signal) => performCancel(id, signal));
    })();
  }

  function reset() {
    if (running.current || (current.current.session && isUploadActive(current.current.session.status))) return;
    record.current = null;
    source.current = null;
    patch(initialView);
  }

  return { view, busy: busyPhases.has(view.phase), start, resume, pause, cancel, reset };
}
