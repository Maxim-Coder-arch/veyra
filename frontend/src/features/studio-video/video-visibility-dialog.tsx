"use client";

import { useId, useRef, useState, type FormEvent } from "react";

import type { StudioVideo, VideoVisibility } from "@/entities/video/studio";
import { visibilityLabel } from "@/entities/video/studio/publication";
import { Modal } from "@/shared/ui/modal";
import { getErrorMessage, workspace } from "@/shared/ui/workspace";

import { useUpdateStudioVisibility } from "./use-video-changes";

const options = Object.entries(visibilityLabel) as [VideoVisibility, string][];

export function VideoVisibilityDialog({ video, userId, onClose, onSaved }: {
  video: StudioVideo;
  userId: string;
  onClose: () => void;
  onSaved: (video: StudioVideo) => void;
}) {
  const change = useUpdateStudioVisibility(userId, video.id);
  const [visibility, setVisibility] = useState(video.visibility);
  const pending = useRef(false);
  const selectId = useId();
  const firstPublication = !video.publishedAt && visibility !== "Private";

  function close() {
    if (!pending.current) onClose();
  }

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (pending.current || visibility === video.visibility) return;
    pending.current = true;
    try {
      onSaved(await change.mutateAsync({ visibility, expectedVisibility: video.visibility }));
    } catch {
      // The mutation error stays visible in the dialog.
    } finally {
      pending.current = false;
    }
  }

  return (
    <Modal closeDisabled={change.isPending} onClose={close} open title="Видимость публикации">
      <form aria-busy={change.isPending} className={workspace.form} onSubmit={(event) => void submit(event)}>
        <p>«{video.title}»</p>
        <div className={workspace.field}>
          <label htmlFor={selectId}>Кто может смотреть</label>
          <select disabled={change.isPending} id={selectId} value={visibility} onChange={(event) => {
            const selected = options.find(([value]) => value === event.target.value);
            if (selected) { setVisibility(selected[0]); change.reset(); }
          }}>
            {options.map(([value, label]) => <option key={value} value={value}>{label}</option>)}
          </select>
          <small>{firstPublication
            ? "После сохранения материал будет опубликован."
            : visibility === "Private" ? "Ссылки на материал перестанут работать для других зрителей."
              : visibility === "Unlisted" ? "Смотреть сможет любой, у кого есть ссылка."
                : "Материал доступен всем зрителям и может появиться в рекомендациях."}</small>
        </div>
        {change.isError && <p className={workspace.error} role="alert">{getErrorMessage(change.error)}</p>}
        <div className={workspace.actions}>
          <button className={workspace.button} disabled={change.isPending} onClick={close} type="button">Отмена</button>
          <button className={workspace.primary} disabled={change.isPending || visibility === video.visibility} type="submit">
            {change.isPending ? "Сохраняем…" : firstPublication ? "Опубликовать" : "Сохранить"}
          </button>
        </div>
      </form>
    </Modal>
  );
}
