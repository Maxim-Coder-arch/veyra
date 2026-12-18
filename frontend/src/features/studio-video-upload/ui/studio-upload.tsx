"use client";

import { useQuery } from "@tanstack/react-query";
import { motion } from "framer-motion";
import { ArrowLeft, ArrowRight, CloudUpload, Pause, RotateCw, X } from "lucide-react";
import Link from "next/link";
import { useRef, useState, type ComponentType, type FormEvent } from "react";

import { categoriesOptions } from "@/entities/category";
import { motionDuration } from "@/shared/config/motion";
import { useAppReducedMotion } from "@/shared/model/appearance";
import { Modal } from "@/shared/ui/modal";
import { WorkspaceError, WorkspaceLoading, workspace } from "@/shared/ui/workspace";

import { uploadListOptions } from "../api/upload-api";
import { videoContentType } from "../model/file";
import { isUploadActive } from "../model/multipart";
import { shortDurationError, type UploadContentType } from "../model/upload-payload";
import { useStudioUpload } from "../model/use-studio-upload";
import { readVideoDuration } from "../model/video-duration";
import { emptyVideoFields, UploadMetadata } from "./upload-metadata";
import { formatVideoSize, UploadSource, type VideoDurationState } from "./upload-source";
import styles from "./video-upload.module.scss";

const phaseLabels = {
  idle: "Выберите видео",
  checking: "Проверяем исходный файл…",
  creating: "Создаём сессию загрузки…",
  restoring: "Сверяем части с хранилищем…",
  saving: "Сохраняем информацию о видео…",
  uploading: "Передаём части видео…",
  paused: "Загрузка приостановлена",
  "file-required": "Нужен исходный файл",
  completing: "Завершаем загрузку…",
  completed: "Исходный файл загружен",
  cancelling: "Отменяем загрузку…",
  cancelled: "Загрузка отменена",
  expired: "Срок действия загрузки истёк",
  error: "Загрузка прервана",
};

export function StudioUpload({ userId, CoverEditor }: {
  userId: string;
  CoverEditor: ComponentType<{ userId: string; videoId: string | null }>;
}) {
  const upload = useStudioUpload(userId);
  const categories = useQuery(categoriesOptions);
  const sessions = useQuery(uploadListOptions(userId));
  const reducedMotion = useAppReducedMotion();
  const [file, setFile] = useState<File | null>(null);
  const [values, setValues] = useState(emptyVideoFields);
  const [contentType, setContentType] = useState<UploadContentType>("Video");
  const [duration, setDuration] = useState<VideoDurationState>({ status: "idle", seconds: null });
  const [inputError, setInputError] = useState<string | null>(null);
  const [coverKey, setCoverKey] = useState(0);
  const [cancelId, setCancelId] = useState<string | null>(null);
  const durationRequest = useRef(0);
  const { phase, session, sent, error, recoveryLimited, pendingCancelId } = upload.view;
  const active = Boolean(session && isUploadActive(session.status));
  const needsFile = !pendingCancelId && (phase === "file-required" || (active && phase === "error" && session?.status !== "Completing"));
  const showForm = !pendingCancelId && !session && (phase === "idle" || phase === "checking" || phase === "creating" || phase === "error");
  const percent = phase === "completed" ? 100 : session ? Math.min(99, Math.floor(sent / session.fileSize * 100)) : 0;
  const durationError = shortDurationError(duration.seconds, contentType);

  function measureDuration(selected: File) {
    const request = ++durationRequest.current;
    setDuration({ status: "reading", seconds: null });
    void readVideoDuration(selected).then((seconds) => {
      if (durationRequest.current !== request) return;
      setDuration(seconds === null ? { status: "unavailable", seconds: null } : { status: "ready", seconds });
    });
  }

  function selectFile(selected: File) {
    setInputError(null);
    try {
      videoContentType(selected);
      setFile(selected);
      if (session && active) {
        upload.resume(session.id, selected);
      } else {
        setValues((current) => ({ ...current, title: current.title || selected.name.replace(/\.[^.]+$/, "").slice(0, 200) }));
        measureDuration(selected);
      }
    } catch (caught) {
      setInputError(caught instanceof Error ? caught.message : "Не удалось открыть выбранный файл.");
    }
  }

  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!file || upload.busy || active) return;
    const metadata = {
      ...values,
      title: values.title.trim(),
      description: values.description.trim(),
    };
    if (!metadata.title) {
      setInputError("Введите название видео.");
      return;
    }
    if (durationError) {
      setInputError(durationError);
      return;
    }
    setInputError(null);
    upload.start(file, metadata, contentType);
  }

  function restart() {
    durationRequest.current += 1;
    setFile(null);
    setInputError(null);
    setContentType("Video");
    setDuration({ status: "idle", seconds: null });
    setValues(emptyVideoFields);
    setCoverKey((key) => key + 1);
    upload.reset();
  }

  const otherSessions = sessions.data?.filter((item) => item.id !== session?.id) ?? [];

  return (
    <div className={workspace.page}>
      <header>
        <div className={workspace.actions}>
          <Link className={workspace.button} href="/studio/content"><ArrowLeft aria-hidden="true" /> К списку видео</Link>
        </div>
        <h1>Загрузка видео</h1>
        <p className={workspace.muted}>Добавьте исходный файл и заполните информацию о видео.</p>
      </header>

      {phase !== "idle" && (
        <section aria-label="Состояние загрузки" className={workspace.panel}>
          <div className={workspace.row}>
            <strong role="status">{phaseLabels[phase]}</strong>
            {session && (active || phase === "completed") && <span className={styles.percent}>{percent}%</span>}
          </div>
          {session && (active || phase === "completed") && (
            <>
              <div aria-label="Прогресс передачи" aria-valuemax={100} aria-valuemin={0} aria-valuenow={percent} className={styles.progress} role="progressbar">
                <motion.div
                  animate={{ scaleX: percent / 100 }}
                  initial={false}
                  transition={{ duration: reducedMotion ? 0 : motionDuration.fast }}
                />
              </div>
              <p className={workspace.muted}>{session.fileName} · {formatVideoSize(sent)} из {formatVideoSize(session.fileSize)}</p>
            </>
          )}
          {error && <p className={phase === "paused" ? workspace.muted : workspace.error} role="alert">{error}</p>}
          {recoveryLimited && <p className={workspace.muted}>Браузер не смог сохранить все данные для восстановления. Не закрывайте страницу до окончания передачи.</p>}
          {phase === "uploading" && <p className={workspace.muted}>При уходе со страницы передача приостановится. Для восстановления браузер может попросить выбрать исходный файл ещё раз.</p>}
          {phase === "completed" && <p className={workspace.muted}>Исходник принят хранилищем. Настройки видимости применятся после подготовки видео.</p>}
          {phase === "expired" && <p className={workspace.muted}>Сессия действует 24 часа. Создайте новую загрузку.</p>}
          <div className={workspace.actions}>
            {phase === "uploading" && (
              <button className={workspace.button} onClick={upload.pause} type="button"><Pause aria-hidden="true" /> Приостановить</button>
            )}
            {!pendingCancelId && session && active && !upload.busy && phase !== "file-required" && (
              <button className={workspace.button} onClick={() => upload.resume(session.id)} type="button"><RotateCw aria-hidden="true" /> Продолжить</button>
            )}
            {!pendingCancelId && session && active && phase !== "completing" && phase !== "cancelling" && session.status !== "Completing" && (
              <button className={workspace.danger} onClick={() => setCancelId(session.id)} type="button"><X aria-hidden="true" /> Отменить загрузку</button>
            )}
            {session && phase === "completed" && (
              <Link className={workspace.primary} href={`/studio/content/${session.videoId}`}>Открыть черновик <ArrowRight aria-hidden="true" /></Link>
            )}
            {pendingCancelId && !upload.busy && (
              <button className={workspace.button} onClick={() => upload.cancel(pendingCancelId)} type="button">Повторить отмену</button>
            )}
            {!pendingCancelId && !active && !showForm && !upload.busy && (
              <button className={workspace.button} onClick={restart} type="button">Загрузить другое видео</button>
            )}
          </div>
        </section>
      )}

      {inputError && <p className={workspace.error} role="alert">{inputError}</p>}
      {needsFile && <UploadSource disabled={upload.busy} file={null} onSelect={selectFile} resume />}
      {showForm && (
        <form aria-busy={upload.busy} className={styles.form} onSubmit={submit}>
          <UploadSource contentType={contentType} disabled={upload.busy} duration={duration} file={file} onSelect={selectFile} resume={false} />
          <div className={styles.details}>
            <UploadMetadata
              categories={categories.data ?? []}
              categoriesFailed={categories.isError}
              categoriesLoading={categories.isPending}
              contentType={contentType}
              disabled={upload.busy}
              onChange={setValues}
              onContentTypeChange={setContentType}
              values={values}
            />
            {durationError && <p className={workspace.error} role="alert">{durationError}</p>}
            {categories.isError && <WorkspaceError error={categories.error} onRetry={() => void categories.refetch()} />}
            {categories.isSuccess && categories.data.length === 0 && (
              <p className={workspace.muted}>Категории ещё не настроены — без категории загрузка недоступна.</p>
            )}
            <div className={workspace.actions}>
              <button className={workspace.primary} disabled={!file || Boolean(durationError) || categories.isError || !categories.data?.some(({ id }) => id === values.categoryId) || upload.busy} type="submit">
                <CloudUpload aria-hidden="true" /> {phase === "error" ? "Повторить загрузку" : "Начать загрузку"}
              </button>
            </div>
          </div>
        </form>
      )}

      {(showForm || active || phase === "completed") && (
        <CoverEditor key={coverKey} userId={userId} videoId={phase === "saving" || phase === "restoring" ? null : session?.videoId ?? null} />
      )}

      {sessions.isPending ? <WorkspaceLoading label="Проверяем незавершённые загрузки" rows={1} /> :
        sessions.isError ? <WorkspaceError error={sessions.error} onRetry={() => void sessions.refetch()} /> :
        otherSessions.length > 0 && (
          <section aria-labelledby="upload-sessions-title" className={workspace.panel}>
            <h2 id="upload-sessions-title">Незавершённые загрузки</h2>
            <ul className={styles.sessions}>
              {otherSessions.map((item) => (
                <li className={workspace.row} key={item.id}>
                  <span><strong>{item.fileName}</strong><small>{formatVideoSize(item.fileSize)} · до {new Date(item.expiresAt).toLocaleString("ru-RU")}</small></span>
                  <div className={workspace.actions}>
                    <button className={workspace.button} disabled={upload.busy || Boolean(pendingCancelId)} onClick={() => upload.resume(item.id)} type="button">Восстановить</button>
                    {item.status !== "Completing" && (
                      <button className={workspace.button} disabled={upload.busy || Boolean(pendingCancelId)} onClick={() => setCancelId(item.id)} type="button">Отменить</button>
                    )}
                  </div>
                </li>
              ))}
            </ul>
          </section>
        )}

      <Modal onClose={() => setCancelId(null)} open={Boolean(cancelId)} title="Отменить загрузку?">
        <div className={workspace.sectionHeading}>
          <p>Переданные части будут удалены из хранилища. Эту загрузку нельзя будет продолжить.</p>
          <div className={workspace.actions}>
            <button className={workspace.button} onClick={() => setCancelId(null)} type="button">Сохранить сессию</button>
            <button className={workspace.danger} onClick={() => { if (cancelId) upload.cancel(cancelId); setCancelId(null); }} type="button">
              Отменить загрузку
            </button>
          </div>
        </div>
      </Modal>
    </div>
  );
}
