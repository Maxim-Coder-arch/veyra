"use client";

import { useId, useRef, useState, type FormEvent } from "react";

import { useCommentAction } from "@/features/video-comments/use-comment-action";

import styles from "./watch-comments.module.scss";

export function CommentComposer({ videoId, viewerId, label, initial = "", saveLabel = "Отправить", onSave, onDone, onCancel }: {
  videoId: string;
  viewerId: string;
  label: string;
  initial?: string;
  saveLabel?: string;
  onSave: (text: string) => Promise<unknown>;
  onDone?: () => void;
  onCancel?: () => void;
}) {
  const [text, setText] = useState(initial);
  const locked = useRef(false);
  const id = useId();
  const action = useCommentAction(videoId, viewerId, onSave, !initial);

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const next = text.trim();
    if (!next || next === initial || locked.current) return;
    locked.current = true;
    try {
      await action.mutateAsync(next);
      setText("");
      onDone?.();
    } catch {
      // The form retains the text and renders the mutation error.
    } finally {
      locked.current = false;
    }
  }

  return (
    <form className={styles.composer} onSubmit={(event) => void submit(event)}>
      <label htmlFor={id}>{label}</label>
      <textarea disabled={action.isPending} id={id} maxLength={2000}
        onChange={(event) => setText(event.target.value)} required rows={2} value={text} />
      {action.isError && <p className={styles.error} role="alert">Не удалось сохранить комментарий. Попробуйте ещё раз.</p>}
      <div className={styles.actions}>
        <button className={styles.primary} disabled={action.isPending || !text.trim() || text.trim() === initial} type="submit">
          {action.isPending ? "Сохраняем…" : saveLabel}
        </button>
        {onCancel && <button disabled={action.isPending} onClick={onCancel} type="button">Отмена</button>}
      </div>
    </form>
  );
}
