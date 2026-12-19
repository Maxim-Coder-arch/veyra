"use client";

import Link from "next/link";
import { useId, useState } from "react";

import { createComment, type CommentSort } from "@/entities/comment";

import { CommentComposer } from "./comment-composer";
import { CommentList } from "./comment-list";
import styles from "./watch-comments.module.scss";

const sorts: { value: CommentSort; label: string }[] = [
  { value: "popular", label: "Популярные" },
  { value: "new", label: "Новые" },
  { value: "old", label: "Старые" },
];

export function WatchComments({ videoId, viewerId, count, panel = false }: {
  videoId: string;
  viewerId: string | null;
  count: number;
  panel?: boolean;
}) {
  const id = useId();
  const headingId = panel ? id : "watch-comments";
  const [sort, setSort] = useState<CommentSort>("popular");

  const composer = viewerId
    ? <CommentComposer videoId={videoId} viewerId={viewerId} label="Добавить комментарий"
        onSave={(text) => createComment(videoId, null, text)} />
    : <p className={styles.hint}><Link href="/auth/login">Войдите</Link>, чтобы участвовать в обсуждении.</p>;

  return (
    <section aria-labelledby={headingId} className={styles.section} data-panel={panel || undefined}>
      <div className={styles.heading}>
        <h2 id={headingId}>Комментарии <span>{count}</span></h2>
        <select aria-label="Сортировка комментариев" value={sort} onChange={(event) => {
          const selected = sorts.find(({ value }) => value === event.target.value);
          if (selected) setSort(selected.value);
        }}>
          {sorts.map(({ value, label }) => <option key={value} value={value}>{label}</option>)}
        </select>
      </div>
      {!panel && composer}
      <div className={styles.discussion} tabIndex={panel ? 0 : undefined}
        aria-label={panel ? "Список комментариев" : undefined} role={panel ? "region" : undefined}>
        <CommentList videoId={videoId} viewerId={viewerId} sort={sort} />
      </div>
      {panel && composer}
    </section>
  );
}
