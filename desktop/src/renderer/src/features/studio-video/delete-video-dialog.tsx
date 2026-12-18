import type { StudioVideo } from "@/entities/video/studio";
import { Modal } from "@/shared/ui/modal";
import { getErrorMessage, workspace } from "@/shared/ui/workspace";

import { useDeleteStudioVideo } from "./use-video-changes";

export const DeleteVideoDialog = ({
  userId,
  video,
  onClose,
  onDeleted,
}: {
  userId: string;
  video: StudioVideo;
  onClose: () => void;
  onDeleted: () => void;
}) => {
  const mutation = useDeleteStudioVideo(userId);

  return (
    <Modal
      onClose={() => {
        if (!mutation.isPending) onClose();
      }}
      open
      title="Удалить видео?"
    >
      <div className={workspace.sectionHeading}>
        <p>Видео «{video.title}» и связанные с ним комментарии будут удалены без возможности восстановления.</p>
        {mutation.isError && (
          <p className={workspace.error} role="alert">
            {getErrorMessage(mutation.error)}
          </p>
        )}
        <div className={workspace.actions}>
          <button autoFocus className={workspace.button} disabled={mutation.isPending} onClick={onClose} type="button">
            Отмена
          </button>
          <button
            className={workspace.danger}
            disabled={mutation.isPending}
            onClick={() => mutation.mutate(video.id, { onSuccess: onDeleted })}
            type="button"
          >
            {mutation.isPending ? "Удаляем…" : "Удалить видео"}
          </button>
        </div>
      </div>
    </Modal>
  );
};
