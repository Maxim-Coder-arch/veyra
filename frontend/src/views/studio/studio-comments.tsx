"use client";

import { useQuery } from "@tanstack/react-query";
import { ChevronLeft, ChevronRight, X } from "lucide-react";
import { useSearchParams } from "next/navigation";
import { useEffect, useRef, useState } from "react";

import { studioCommentsOptions } from "@/entities/studio/comments";
import { ApiError } from "@/shared/api/http";
import { useCurrentUser } from "@/shared/model/auth";
import { WorkspaceError, WorkspaceLoading } from "@/shared/ui/workspace";

import { CommentRow } from "./comments/comment-row";
import { CommentFilters } from "./comments/filters";
import { commentsHref, readCommentsLocation, type CommentsLocation } from "./comments/location";
import styles from "./comments/comments.module.scss";

export function StudioCommentsPage() {
  const params = useSearchParams();
  const userId = useCurrentUser().data?.id ?? "";
  const location = readCommentsLocation(params);
  const { page, focus, ...filters } = location;
  const query = useQuery(studioCommentsOptions(userId, page, 20, focus, filters));
  const [notice, setNotice] = useState("");
  const focusHeading = useRef<HTMLHeadingElement>(null);
  const selected = query.data?.focus;
  const selectedId = selected?.id;

  useEffect(() => {
    if (selectedId) focusHeading.current?.focus();
  }, [selectedId]);

  function update(changes: Partial<CommentsLocation>) {
    const href = commentsHref({ ...location, ...changes });
    if (href !== commentsHref(location)) window.history.pushState(null, "", href);
  }

  const rowActions = {
    userId,
    onFocus: (id: string) => update({ focus: id }),
    onNotice: setNotice,
    retainReplyContext: location.reply === "unanswered",
  };
  const pageItems = query.data?.items ?? [];
  const visible = pageItems.filter((item) => item.id !== selectedId);
  const hasFilters = Boolean(filters.search || filters.contentType || filters.reply !== "all");
  const noAccess = query.error instanceof ApiError && [401, 403, 404].includes(query.error.status);

  return (
    <div className={styles.page}>
      <header className={styles.hero}><h1>Комментарии</h1><p>Обсуждения ваших видео и Shorts.</p></header>
      <section className={styles.panel} aria-labelledby="discussion-heading">
        <h2 id="discussion-heading">Обсуждения канала</h2>
        <CommentFilters location={location} onChange={(changes) => { setNotice(""); update({ ...changes, page: 1 }); }} />
        <p className={styles.notice} role="status">{notice}</p>
        {query.isPending ? (
          <WorkspaceLoading label={page > 1 ? `Загрузка страницы ${page}` : "Загрузка комментариев"} />
        ) : !query.data ? noAccess ? (
          <p role="alert" className={styles.note}>Комментарии канала недоступны для этого аккаунта.</p>
        ) : (
          <WorkspaceError error={query.error} onRetry={() => void query.refetch()} />
        ) : (
          <>
            {query.isError && <WorkspaceError error={query.error} onRetry={() => void query.refetch()} />}
            {focus && <section className={styles.focus} aria-labelledby="selected-comment-heading">
              <header>
                <h3 id="selected-comment-heading" ref={focusHeading} tabIndex={-1}>Выбранный комментарий</h3>
                <button aria-label="Закрыть выбранный комментарий" type="button" onClick={() => update({ focus: undefined })}><X aria-hidden="true" /></button>
              </header>
              {selected ? <ul className={styles.list}>
                <CommentRow key={selected.id} comment={selected} context={selected} focused {...rowActions} />
              </ul> : <p className={styles.note} role="status">Комментарий недоступен.</p>}
            </section>}
            {visible.length > 0 && <ul aria-label="Комментарии канала" className={styles.list}>
              {visible.map((item) => <CommentRow key={item.id} comment={item} context={item} {...rowActions} />)}
            </ul>}
            {!pageItems.length && <p className={styles.empty}>
              {hasFilters ? "По этим фильтрам ничего не найдено."
                : page > 1 ? "На этой странице больше нет комментариев."
                : filters.status === "deleted" ? "Удалённых комментариев пока нет." : "К вашим публикациям пока нет комментариев."}
            </p>}
            {(page > 1 || query.data.hasMore) && <nav aria-label="Страницы комментариев" className={styles.pagination}>
              <button aria-label="Предыдущая страница" type="button" disabled={page === 1 || query.isFetching}
                onClick={() => update({ page: page - 1 })}><ChevronLeft aria-hidden="true" /></button>
              <span>Страница {page}</span>
              <button aria-label="Следующая страница" type="button" disabled={!query.data.hasMore || query.isFetching}
                onClick={() => update({ page: page + 1 })}><ChevronRight aria-hidden="true" /></button>
            </nav>}
          </>
        )}
      </section>
    </div>
  );
}
