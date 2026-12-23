"use client";

import { useQuery } from "@tanstack/react-query";
import { ArrowRight, UserRound } from "lucide-react";
import Link from "next/link";

import { studioCommentsOptions, type StudioComment } from "@/entities/studio/comments";
import { WorkspaceError, WorkspaceLoading } from "@/shared/ui/workspace";

import { timestamp } from "@/entities/studio/analytics-format";
import styles from "./dashboard.module.scss";

export function StudioCommentRow({ item, focused = false, link = false }: { item: StudioComment; focused?: boolean; link?: boolean }) {
  const watch = item.contentType === "Short" ? "/shorts" : "/video";
  return (
    <li className={styles.comment} data-focused={focused || undefined} id={`studio-comment-${item.id}`}>
      <span className={styles.commentAvatar}>
        <UserRound aria-hidden="true" />
        {item.authorAvatarUrl && <img alt="" loading="lazy" src={item.authorAvatarUrl}
          onError={(event) => { event.currentTarget.hidden = true; }} />}
      </span>
      <div>
        <div className={styles.commentHeader}>
          <strong>{item.authorName || "Зритель"}</strong>
          <time dateTime={item.createdAt}>{timestamp.format(new Date(item.createdAt))} UTC</time>
        </div>
        <p>{item.text}</p>
        <Link className={styles.jump} href={link ? `/studio/comments?focus=${item.id}` : `${watch}/${item.videoId}#watch-comments`}>
          {item.videoTitle} <ArrowRight aria-hidden="true" />
        </Link>
      </div>
    </li>
  );
}

export function DashboardComments({ userId }: { userId: string }) {
  const query = useQuery(studioCommentsOptions(userId, 1, 5));
  return (
    <section aria-labelledby="latest-comments" className={styles.panel}>
      <header className={styles.sectionHeader}>
        <h2 id="latest-comments">Последние комментарии</h2>
        <Link className={styles.jump} href="/studio/comments">Все комментарии <ArrowRight aria-hidden="true" /></Link>
      </header>
      {query.isPending ? <WorkspaceLoading label="Загрузка комментариев" rows={2} /> : !query.data ? (
        <WorkspaceError error={query.error} onRetry={() => void query.refetch()} />
      ) : query.data.items.length ? (
        <ul className={styles.list}>{query.data.items.map((item) => <StudioCommentRow key={item.id} item={item} link />)}</ul>
      ) : <p className={styles.empty}>К вашим публикациям пока нет комментариев.</p>}
    </section>
  );
}
