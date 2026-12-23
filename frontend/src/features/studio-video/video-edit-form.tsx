"use client";

import { useQueryClient } from "@tanstack/react-query";
import { RotateCcw, Save } from "lucide-react";
import { useEffect, useRef, useState, type FormEvent } from "react";

import type { Category } from "@/entities/category";
import { studioVideoOptions, type StudioVideo, type VideoFields } from "@/entities/video/studio";
import { VideoMetadataFields } from "@/entities/video/studio/metadata-fields";
import { ApiError } from "@/shared/api/http";
import { getErrorMessage, workspace } from "@/shared/ui/workspace";

import { useUpdateStudioVideo } from "./use-video-changes";

type FieldErrors = Partial<Record<"title" | "description" | "categoryId", string>>;
type Feedback = { type: "error" | "success" | "conflict"; text: string };

function metadata(video: StudioVideo): VideoFields {
  return { title: video.title, description: video.description, visibility: video.visibility, categoryId: video.categoryId };
}

export function VideoEditForm({ userId, video, categories, onDirtyChange }: {
  userId: string;
  video: StudioVideo;
  categories: Category[];
  onDirtyChange: (dirty: boolean) => void;
}) {
  const update = useUpdateStudioVideo(userId, video.id);
  const client = useQueryClient();
  const [values, setValues] = useState(() => metadata(video));
  const [original, setOriginal] = useState(() => metadata(video));
  const [errors, setErrors] = useState<FieldErrors>({});
  const [feedback, setFeedback] = useState<Feedback | null>(null);
  const [reloading, setReloading] = useState(false);
  const locked = useRef(false);
  const busy = update.isPending || reloading;
  const dirty = values.title !== original.title || values.description !== original.description ||
    values.categoryId !== original.categoryId || values.visibility !== original.visibility;

  useEffect(() => onDirtyChange(dirty), [dirty, onDirtyChange]);

  function reset(current: VideoFields) {
    setValues(current);
    setOriginal(current);
    setErrors({});
    setFeedback(null);
  }

  async function reload() {
    if (locked.current) return;
    locked.current = true;
    setReloading(true);
    try {
      const current = await client.fetchQuery({ ...studioVideoOptions(userId, video.id), staleTime: 0 });
      reset(metadata(current));
    } catch (error) {
      setFeedback({ type: "conflict", text: getErrorMessage(error) });
    } finally {
      locked.current = false;
      setReloading(false);
    }
  }

  async function save(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!dirty || locked.current) return;

    const fields = { title: values.title.trim(), description: values.description.trim(), categoryId: values.categoryId };
    const fieldErrors: FieldErrors = {};
    if (!fields.title || fields.title.length > 200) fieldErrors.title = "Введите название до 200 символов.";
    if (fields.description.length > 5000) fieldErrors.description = "Описание должно содержать не более 5000 символов.";
    if (!categories.some(({ id }) => id === fields.categoryId)) fieldErrors.categoryId = "Выберите доступную категорию.";
    setErrors(fieldErrors);
    if (Object.keys(fieldErrors).length) return;

    locked.current = true;
    setFeedback(null);
    try {
      const saved = await update.mutateAsync({
        ...fields,
        visibility: video.isReadyForPlayback && original.visibility !== values.visibility ? values.visibility : undefined,
        expected: original,
      });
      reset(metadata(saved));
      setFeedback({ type: "success", text: "Изменения сохранены." });
    } catch (error) {
      setFeedback({ type: error instanceof ApiError && error.status === 409 ? "conflict" : "error", text: getErrorMessage(error) });
    } finally {
      locked.current = false;
    }
  }

  return (
    <form aria-busy={busy} className={workspace.panel} noValidate onSubmit={(event) => void save(event)}>
      <h2>Информация о материале</h2>
      <VideoMetadataFields categories={categories} disabled={busy} errors={errors} showLimits
        onChange={(fields) => { setValues(fields); setErrors({}); if (feedback?.type !== "conflict") setFeedback(null); }}
        values={values} visibilityEditable={video.isReadyForPlayback} />
      {feedback && <p className={feedback.type === "success" ? workspace.success : workspace.error}
        role={feedback.type === "success" ? "status" : "alert"}>{feedback.text}</p>}
      <div className={workspace.actions}>
        {feedback?.type === "conflict" ? (
          <button className={workspace.button} disabled={busy} onClick={() => void reload()} type="button">
            <RotateCcw aria-hidden="true" /> {reloading ? "Обновляем…" : "Сбросить правки и загрузить актуальные данные"}
          </button>
        ) : (
          <button className={workspace.button} disabled={!dirty || busy} onClick={() => reset(original)} type="button">Отменить изменения</button>
        )}
        <button className={workspace.primary} disabled={!dirty || busy || feedback?.type === "conflict"} type="submit">
          <Save aria-hidden="true" /> {update.isPending ? "Сохраняем…" : "Сохранить изменения"}
        </button>
      </div>
    </form>
  );
}
