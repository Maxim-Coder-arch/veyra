"use client";

import { CommentTextForm } from "@/features/video-comments/comment-text-form";
import { useCommentAction } from "@/features/video-comments/use-comment-action";

import styles from "./watch-comments.module.scss";

export function CommentComposer({ videoId, viewerId, label, initial, saveLabel, onSave, onDone, onCancel }: {
  videoId: string;
  viewerId: string;
  label: string;
  initial?: string;
  saveLabel?: string;
  onSave: (text: string) => Promise<unknown>;
  onDone?: () => void;
  onCancel?: () => void;
}) {
  const action = useCommentAction(videoId, viewerId, onSave, !initial);

  return <CommentTextForm label={label} initial={initial} saveLabel={saveLabel} classes={{
    composer: styles.composer, error: styles.error, actions: styles.actions, primary: styles.primary,
  }}
    pending={action.isPending} error={action.isError ? "Не удалось сохранить комментарий. Попробуйте ещё раз." : undefined}
    onSave={action.mutateAsync} onDone={onDone} onCancel={onCancel} />;
}
