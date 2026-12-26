"use client";

import { useQuery } from "@tanstack/react-query";
import { ArrowRight, CheckCircle2, Film } from "lucide-react";
import Link from "next/link";

import { studioDashboardContentOptions, type StudioPublication } from "@/entities/studio";
import { videoCardHover } from "@/entities/video";
import { useStudioThumbnail } from "@/entities/video/studio/use-studio-thumbnail";
import { WorkspaceError, WorkspaceLoading } from "@/shared/ui/workspace";

import styles from "./dashboard.module.scss";

const date = new Intl.DateTimeFormat("ru", { dateStyle: "medium", timeZone: "UTC" });
const number = new Intl.NumberFormat("ru");
const visibility = { Public: "Публичное", Private: "Приватное", Unlisted: "По ссылке" };
const statuses = {
  processing: { title: "Загрузка и обработка", description: "Файл загружается или готовится к просмотру." },
  failed: { title: "Ошибки", description: "Обработка завершилась ошибкой." },
  unpublished: { title: "Неопубликованные", description: "Видео готовы к первой публикации." },
};
const statusLabel = { Uploading: "Загрузка", Processing: "Обработка", Failed: "Ошибка", Ready: "Готово" };

function Publication({ item, userId }: { item: StudioPublication; userId: string }) {
  const { src } = useStudioThumbnail(userId, item.id, item.thumbnailUrl);
  return (
    <li className={styles.publication}>
      <Link href={`/studio/content/${item.id}`} {...videoCardHover(item.id, styles.publicationTitle)}>
        <span className={styles.thumbnail}>
          <Film aria-hidden="true" />
          {src && <img alt="" loading="lazy" src={src} onError={(event) => { event.currentTarget.hidden = true; }} />}
        </span>
        <span><strong>{item.title}</strong><small>{item.contentType === "Short" ? "Shorts" : "Видео"}</small></span>
      </Link>
      <span className={styles.publicationMeta}>
        <time dateTime={item.publishedAt}>{date.format(new Date(item.publishedAt))}</time>
        <small>{visibility[item.visibility]}</small>
      </span>
      <dl className={styles.publicationCounts}>
        <div><dt>Просмотры</dt><dd>{number.format(item.viewsCount)}</dd></div>
        <div><dt>Комментарии</dt><dd>{number.format(item.commentsCount)}</dd></div>
        <div><dt>Лайки</dt><dd>{number.format(item.likesCount)}</dd></div>
      </dl>
    </li>
  );
}

export function DashboardContent({ userId }: { userId: string }) {
  const query = useQuery(studioDashboardContentOptions(userId));
  if (query.isPending) return <WorkspaceLoading label="Загрузка контента канала" />;
  if (!query.data) return <WorkspaceError error={query.error} onRetry={() => void query.refetch()} />;

  return (
    <>
      <section aria-labelledby="latest-publications" className={styles.panel}>
        <header className={styles.sectionHeader}>
          <h2 id="latest-publications">Последние публикации</h2>
          <Link className={styles.jump} href="/studio/content">Весь контент <ArrowRight aria-hidden="true" /></Link>
        </header>
        {query.data.publications.length ? (
          <ul className={styles.list}>{query.data.publications.map((item) =>
            <Publication item={item} key={item.id} userId={userId} />)}</ul>
        ) : <p className={styles.empty}>Опубликованных видео и Shorts пока нет.</p>}
      </section>

      <section aria-labelledby="content-health" className={styles.panel}>
        <header className={styles.sectionHeader}><h2 id="content-health">Состояние контента</h2></header>
        <div className={styles.buckets}>
          {query.data.buckets.map(({ filter, count, items }) => (
            <section className={styles.bucket} key={filter}>
              <h3>{statuses[filter].title} <span>{number.format(count)}</span></h3>
              <p>{statuses[filter].description}</p>
              {items.length ? <ul className={styles.list}>{items.map(({ id, title, status }) => (
                <li key={id}><Link href={`/studio/content/${id}`}>{title}</Link><small>{statusLabel[status]}</small></li>
              ))}</ul> : <p className={styles.healthy}><CheckCircle2 aria-hidden="true" /> Нет видео в этом состоянии</p>}
              <Link className={styles.jump} href={`/studio/content?status=${filter}`}>Открыть в контенте <ArrowRight aria-hidden="true" /></Link>
            </section>
          ))}
        </div>
      </section>
    </>
  );
}
