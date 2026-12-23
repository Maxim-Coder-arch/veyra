"use client";

import { useQuery } from "@tanstack/react-query";
import { useState } from "react";

import { studioCommentsOptions } from "@/entities/studio/comments";
import { useCurrentUser } from "@/shared/model/auth";
import { WorkspaceError, WorkspaceLoading } from "@/shared/ui/workspace";

import { StudioCommentRow } from "./dashboard/dashboard-comments";
import styles from "./dashboard/dashboard.module.scss";

export function StudioCommentsPage({ focus }: { focus?: string }) {
  const userId = useCurrentUser().data?.id ?? "";
  const [page, setPage] = useState(1);
  const query = useQuery(studioCommentsOptions(userId, page, 20, focus));
  const selected = query.data?.focus;

  return (
    <div className={styles.page}>
      <h1>Комментарии</h1>
      <section aria-label="Комментарии к публикациям" className={styles.panel}>
        {query.isPending ? <WorkspaceLoading label="Загрузка комментариев" /> : !query.data ? (
          <WorkspaceError error={query.error} onRetry={() => void query.refetch()} />
        ) : (
          <>
            {page === 1 && focus && !selected && <p className={styles.note} role="status">Этот комментарий недоступен.</p>}
            {page === 1 && selected && <ul aria-label="Выбранный комментарий" className={styles.list}>
              <StudioCommentRow item={selected} focused />
            </ul>}
            {query.data.items.length ? (
              <ul className={styles.list}>{query.data.items.filter((item) => page !== 1 || item.id !== selected?.id)
                .map((item) => <StudioCommentRow key={item.id} item={item} />)}</ul>
            ) : <p className={styles.empty}>На этой странице пока нет комментариев.</p>}
            <nav aria-label="Страницы комментариев" className={styles.pagination}>
              <button disabled={page === 1} type="button" onClick={() => setPage(page - 1)}>Назад</button>
              <span>Страница {page}</span>
              <button disabled={!query.data.hasMore} type="button" onClick={() => setPage(page + 1)}>Далее</button>
            </nav>
          </>
        )}
      </section>
    </div>
  );
}
