"use client";

import { useId, useRef, useState, type FormEvent } from "react";

interface CommentTextFormProps {
  label: string;
  initial?: string;
  saveLabel?: string;
  pending: boolean;
  error?: string;
  classes: { composer: string; error: string; actions: string; primary: string };
  onSave: (text: string) => Promise<unknown>;
  onDone?: () => void;
  onCancel?: () => void;
}

export function CommentTextForm({
  label, initial = "", saveLabel = "Отправить", pending, error, classes, onSave, onDone, onCancel,
}: CommentTextFormProps) {
  const [text, setText] = useState(initial);
  const locked = useRef(false);
  const id = useId();

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const next = text.trim();
    if (!next || next === initial || locked.current) return;
    locked.current = true;
    try {
      await onSave(next);
      setText("");
      onDone?.();
    } catch {
      // The form retains its text on mutation errors.
    } finally {
      locked.current = false;
    }
  }

  return (
    <form className={classes.composer} onSubmit={(event) => void submit(event)}>
      <label htmlFor={id}>{label}</label>
      <textarea disabled={pending} id={id} maxLength={2000}
        onChange={(event) => setText(event.target.value)} required rows={2} value={text} />
      {error && <p className={classes.error} role="alert">{error}</p>}
      <div className={classes.actions}>
        <button className={classes.primary} disabled={pending || !text.trim() || text.trim() === initial} type="submit">
          {pending ? "Сохраняем…" : saveLabel}
        </button>
        {onCancel && <button disabled={pending} onClick={onCancel} type="button">Отмена</button>}
      </div>
    </form>
  );
}
