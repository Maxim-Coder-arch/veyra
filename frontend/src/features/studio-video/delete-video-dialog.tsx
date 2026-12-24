"use client";

import { useRef } from "react";

import type { StudioVideo } from "@/entities/video/studio";
import { Modal } from "@/shared/ui/modal";
import { getErrorMessage, workspace } from "@/shared/ui/workspace";

import { useDeleteStudioVideo } from "./use-video-changes";

export function DeleteVideoDialog({ userId, video, onClose, onDeleted }: {
  userId: string;
  video: StudioVideo;
  onClose: () => void;
  onDeleted: () => void;
}) {
  const mutation = useDeleteStudioVideo(userId);
  const pending = useRef(false);
  async function remove() {
    if (pending.current) return;
    pending.current = true;
    try {
      await mutation.mutateAsync(video.id);
      onDeleted();
    } catch {
      // The mutation error stays visible in the dialog.
    } finally {
      pending.current = false;
    }
  }

  return (
    <Modal closeDisabled={mutation.isPending} onClose={() => { if (!pending.current) onClose(); }} open title="Удалить видео?">
      <div className={workspace.sectionHeading}>
        <p>«{video.title}» исчезнет из канала. Ссылки перестанут работать, а комментарии и реакции будут удалены без возможности восстановления.</p>
        {mutation.isError && <p className={workspace.error} role="alert">{getErrorMessage(mutation.error)}</p>}
        <div className={workspace.actions}>
          <button autoFocus className={workspace.button} disabled={mutation.isPending} onClick={onClose} type="button">Отмена</button>
          <button
            className={workspace.danger}
            disabled={mutation.isPending}
            onClick={() => void remove()}
            type="button"
          >
            {mutation.isPending ? "Удаляем…" : "Удалить видео"}
          </button>
        </div>
      </div>
    </Modal>
  );
}
