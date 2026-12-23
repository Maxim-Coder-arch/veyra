"use client";

import { useQuery } from "@tanstack/react-query";
import { ImagePlus, Trash2, Upload, X } from "lucide-react";
import { useEffect, useEffectEvent, useId, useRef, useState } from "react";

import { studioVideoOptions } from "@/entities/video/studio";
import { useStudioThumbnail } from "@/entities/video/studio/use-studio-thumbnail";
import { useObjectUrl } from "@/shared/lib/object-url";
import { getErrorMessage, workspace } from "@/shared/ui/workspace";

import { useStudioCoverMutation } from "./use-video-changes";
import styles from "./video-cover-editor.module.scss";

const acceptedTypes = "image/jpeg,image/png,image/webp,.jpg,.jpeg,.png,.webp";
const sizeLimit = 3 * 1024 * 1024;

export function VideoCoverEditor({ videoId, userId, onDirtyChange }: {
  videoId: string | null;
  userId: string;
  onDirtyChange?: (dirty: boolean) => void;
}) {
  const titleId = useId();
  const inputRef = useRef<HTMLInputElement>(null);
  const autoUpload = useRef<File | null>(null);
  const submitting = useRef(false);
  const [file, setFile] = useState<File | null>(null);
  const [error, setError] = useState("");
  const [notice, setNotice] = useState("");
  const [brokenPreview, setBrokenPreview] = useState(false);
  const [progress, setProgress] = useState(0);
  const query = useQuery({ ...studioVideoOptions(userId, videoId ?? ""), enabled: Boolean(userId && videoId) });
  const image = useStudioThumbnail(userId, videoId ?? "", query.data?.thumbnailUrl ?? null);
  const preview = useObjectUrl(file);
  const mutation = useStudioCoverMutation(userId, videoId);

  useEffect(() => onDirtyChange?.(Boolean(file)), [file, onDirtyChange]);

  function choose(candidate: File | undefined) {
    if (!candidate) return;
    if (!candidate.size || candidate.size > sizeLimit || !/\.(jpe?g|png|webp)$/i.test(candidate.name)) {
      autoUpload.current = null;
      setFile(null);
      setError("Выберите JPG, PNG или WebP размером до 3 МБ.");
      return;
    }

    mutation.reset();
    setError("");
    setNotice("");
    setBrokenPreview(false);
    setFile(candidate);
    autoUpload.current = videoId ? null : candidate;
  }

  function save(candidate: File | null) {
    if (!videoId || submitting.current || (candidate && brokenPreview)) return;
    submitting.current = true;
    setError("");
    setNotice("");
    setProgress(0);
    mutation.mutate({ file: candidate, onProgress: setProgress }, {
      onSettled: () => { submitting.current = false; },
      onSuccess: () => {
        setFile(null);
        setNotice(candidate ? "Обложка сохранена." : "Пользовательская обложка удалена.");
      },
    });
  }

  const saveAfterCreate = useEffectEvent(() => {
    const candidate = autoUpload.current;
    if (!videoId || !candidate) return;
    autoUpload.current = null;
    save(candidate);
  });

  useEffect(() => { saveAfterCreate(); }, [videoId]);

  function clearSelection() {
    autoUpload.current = null;
    setFile(null);
    setBrokenPreview(false);
    setError("");
    mutation.reset();
  }

  const src = preview ?? image.src;
  const displayedError = brokenPreview ? "Не удалось открыть выбранное изображение. Выберите другой файл." : error || (mutation.isError ? getErrorMessage(mutation.error) : "");

  return (
    <section aria-busy={mutation.isPending} aria-labelledby={titleId} className={workspace.panel}>
      <div className={workspace.sectionHeading}>
        <h2 id={titleId}>Обложка</h2>
        <p className={workspace.muted}>JPG, PNG или WebP · до 3 МБ</p>
      </div>
      <div className={styles.frame}>
        <ImagePlus aria-hidden="true" />
        {src && !brokenPreview && <img alt={preview ? "Предпросмотр выбранной обложки" : "Текущая обложка видео"}
          key={src} onError={(event) => {
            if (preview) setBrokenPreview(true);
            else event.currentTarget.hidden = true;
          }} src={src} />}
      </div>

      <input
        accept={acceptedTypes}
        disabled={mutation.isPending}
        hidden
        onChange={(event) => {
          choose(event.target.files?.[0]);
          event.target.value = "";
        }}
        ref={inputRef}
        type="file"
      />

      <div className={workspace.actions}>
        <button className={workspace.button} disabled={mutation.isPending} onClick={() => inputRef.current?.click()} type="button">
          <Upload aria-hidden="true" /> {src ? "Выбрать другую обложку" : "Выбрать обложку"}
        </button>
        {file && videoId && (
          <button className={workspace.primary} disabled={mutation.isPending || brokenPreview} onClick={() => save(file)} type="button">
            {mutation.isError ? "Повторить загрузку обложки" : "Сохранить обложку"}
          </button>
        )}
        {file ? (
          <button className={workspace.button} disabled={mutation.isPending} onClick={clearSelection} type="button">
            <X aria-hidden="true" /> Сбросить выбор
          </button>
        ) : query.data?.hasCustomThumbnail && (
          <button className={workspace.danger} disabled={mutation.isPending} onClick={() => save(null)} type="button">
            <Trash2 aria-hidden="true" /> Удалить обложку
          </button>
        )}
      </div>

      {file && !videoId && <p className={workspace.muted}>Обложка отправится после создания черновика.</p>}
      {mutation.isPending && <p role="status">{mutation.variables?.file ? `Загрузка обложки · ${progress}%` : "Удаляем обложку…"}</p>}
      {notice && <p className={workspace.success} role="status">{notice}</p>}
      {displayedError && <p className={workspace.error} role="alert">{displayedError}</p>}
      {(query.isError || image.failed) && (
        <div className={workspace.actions}>
          <p className={workspace.muted}>Не удалось получить текущую обложку.</p>
          <button className={workspace.button} onClick={() => void (query.isError ? query.refetch() : image.retry())} type="button">Повторить</button>
        </div>
      )}
    </section>
  );
}
