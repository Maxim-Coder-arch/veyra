"use client";

import { Save } from "lucide-react";
import { useState, type FormEvent } from "react";

import type { Category } from "@/entities/category";
import { VideoMetadataFields } from "@/entities/video/studio/metadata-fields";
import type { StudioVideo, VideoFields } from "@/entities/video/studio";
import { getErrorMessage, workspace } from "@/shared/ui/workspace";

import { useUnsavedVideo } from "./use-unsaved-video";
import { useUpdateStudioVideo } from "./use-video-changes";

const TITLE_LIMIT = 200;
const DESCRIPTION_LIMIT = 5000;

function toFields(video: StudioVideo): VideoFields {
  return {
    title: video.title,
    description: video.description,
    visibility: video.visibility,
    categoryId: video.categoryId,
  };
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
    values.categoryId !== original.categoryId || values.visibility !== original.visibility;

  useUnsavedVideo(dirty);

  async function save(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!dirty || update.isPending) return;

    const fields = {
      title: values.title.trim(),
      description: values.description.trim(),
      categoryId: values.categoryId,
      visibility: values.visibility,
    };

    let error = "";
    if (!fields.title || fields.title.length > TITLE_LIMIT) error = "Введите название до 200 символов.";
    else if (fields.description.length > DESCRIPTION_LIMIT) error = "Описание должно содержать не более 5000 символов.";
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
      <VideoMetadataFields
        categories={categories}
        disabled={update.isPending}
        onChange={(fields) => { setValues(fields); setFeedback(null); }}
        values={values}
      />
      {video.videoUrl && (
        <div className={workspace.field}>
          <label htmlFor="studio-video-url">Ссылка на исходное видео</label>
          <input id="studio-video-url" readOnly value={video.videoUrl} />
        </div>
      )}
      {feedback && <p className={workspace[feedback.type]} role={feedback.type === "error" ? "alert" : "status"}>{feedback.text}</p>}
      <div className={workspace.actions}>
        <button className={workspace.primary} disabled={!dirty || update.isPending || !categories.some(({ id }) => id === values.categoryId)} type="submit">
          <Save aria-hidden="true" /> {update.isPending ? "Сохраняем…" : "Сохранить изменения"}
        </button>
      </div>
    </form>
  );
}
