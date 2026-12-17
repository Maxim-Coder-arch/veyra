"use client";

import { Save } from "lucide-react";
import { useState, type FormEvent } from "react";

import type { Category } from "@/entities/category";
import type { StudioVideo, VideoFields } from "@/entities/video/studio";
import { getErrorMessage, workspace } from "@/shared/ui/workspace";

import { useUnsavedVideo } from "./use-unsaved-video";
import { useUpdateStudioVideo } from "./use-video-changes";

const TITLE_LIMIT = 200;
const DESCRIPTION_LIMIT = 5000;
const URL_LIMIT = 2000;

function toFields(video: StudioVideo): VideoFields {
  return {
    title: video.title,
    description: video.description,
    videoUrl: video.videoUrl,
    thumbnailUrl: video.thumbnailUrl,
    categoryId: video.categoryId,
  };
}

function isHttpUrl(value: string) {
  if (!/^https?:\/\//i.test(value)) return false;
  try {
    return Boolean(new URL(value).hostname);
  } catch {
    return false;
  }
}

export function VideoEditForm({ userId, video, categories }: {
  userId: string;
  video: StudioVideo;
  categories: Category[];
}) {
  const update = useUpdateStudioVideo(userId, video.id);
  const [values, setValues] = useState(() => toFields(video));
  const [original, setOriginal] = useState(() => toFields(video));
  const [feedback, setFeedback] = useState<{ type: "error" | "success"; text: string } | null>(null);
  const dirty = values.title !== original.title || values.description !== original.description ||
    values.videoUrl !== original.videoUrl || values.thumbnailUrl !== original.thumbnailUrl ||
    values.categoryId !== original.categoryId;

  useUnsavedVideo(dirty);

  function setField<K extends keyof VideoFields>(name: K, value: VideoFields[K]) {
    setValues((current) => ({ ...current, [name]: value }));
    setFeedback(null);
  }

  async function save(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!dirty || update.isPending) return;

    const fields = {
      title: values.title.trim(),
      description: values.description.trim(),
      videoUrl: values.videoUrl.trim(),
      thumbnailUrl: values.thumbnailUrl?.trim() || null,
      categoryId: values.categoryId,
    };

    let error = "";
    if (!fields.title || fields.title.length > TITLE_LIMIT) error = "Введите название до 200 символов.";
    else if (fields.description.length > DESCRIPTION_LIMIT) error = "Описание должно содержать не более 5000 символов.";
    else if (fields.videoUrl.length > URL_LIMIT || !isHttpUrl(fields.videoUrl)) error = "Укажите корректную ссылку на видео с http:// или https://.";
    else if (fields.thumbnailUrl && (fields.thumbnailUrl.length > URL_LIMIT || !isHttpUrl(fields.thumbnailUrl))) error = "Укажите корректную ссылку на миниатюру с http:// или https://.";
    else if (!categories.some(({ id }) => id === fields.categoryId)) error = "Выберите категорию.";

    if (error) {
      setFeedback({ type: "error", text: error });
      return;
    }

    setFeedback(null);
    try {
      const updated = toFields(await update.mutateAsync(fields));
      setValues(updated);
      setOriginal(updated);
      setFeedback({ type: "success", text: "Изменения сохранены." });
    } catch (caught) {
      setFeedback({ type: "error", text: getErrorMessage(caught) });
    }
  }

  return (
    <form aria-busy={update.isPending} className={workspace.panel} onSubmit={save}>
      <div className={workspace.field}>
        <label htmlFor="studio-video-title">Название</label>
        <input id="studio-video-title" maxLength={TITLE_LIMIT} onChange={(event) => setField("title", event.target.value)} readOnly={update.isPending} required value={values.title} />
      </div>
      <div className={workspace.field}>
        <label htmlFor="studio-video-description">Описание</label>
        <textarea id="studio-video-description" maxLength={DESCRIPTION_LIMIT} onChange={(event) => setField("description", event.target.value)} readOnly={update.isPending} rows={6} value={values.description} />
      </div>
      <div className={workspace.field}>
        <label htmlFor="studio-video-url">Ссылка на видео</label>
        <input id="studio-video-url" maxLength={URL_LIMIT} onChange={(event) => setField("videoUrl", event.target.value)} readOnly={update.isPending} required type="url" value={values.videoUrl} />
      </div>
      <div className={workspace.field}>
        <label htmlFor="studio-video-thumbnail">Ссылка на миниатюру</label>
        <input id="studio-video-thumbnail" maxLength={URL_LIMIT} onChange={(event) => setField("thumbnailUrl", event.target.value || null)} readOnly={update.isPending} type="url" value={values.thumbnailUrl ?? ""} />
      </div>
      <div className={workspace.field}>
        <label htmlFor="studio-video-category">Категория</label>
        <select disabled={update.isPending} id="studio-video-category" onChange={(event) => setField("categoryId", event.target.value)} required value={values.categoryId}>
          <option value="">Выберите категорию</option>
          {!categories.some(({ id }) => id === values.categoryId) && values.categoryId && <option disabled value={values.categoryId}>Категория недоступна</option>}
          {categories.map(({ id, name }) => <option key={id} value={id}>{name}</option>)}
        </select>
      </div>
      {feedback && <p className={workspace[feedback.type]} role={feedback.type === "error" ? "alert" : "status"}>{feedback.text}</p>}
      <div className={workspace.actions}>
        <button className={workspace.primary} disabled={!dirty || update.isPending || !categories.length} type="submit">
          <Save aria-hidden="true" /> {update.isPending ? "Сохраняем…" : "Сохранить изменения"}
        </button>
      </div>
    </form>
  );
}
