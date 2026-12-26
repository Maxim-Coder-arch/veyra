"use client";

import { useQuery } from "@tanstack/react-query";
import { ChevronLeft, ChevronRight, Film, Smartphone } from "lucide-react";
import Link from "next/link";

import { contentAnalyticsOptions, type PublicationAnalytics } from "@/entities/studio/analytics-workspace";
import { date } from "@/entities/studio/analytics-format";
import { videoCardHover } from "@/entities/video";
import { useStudioThumbnail } from "@/entities/video/studio/use-studio-thumbnail";
import { WorkspaceError, WorkspaceLoading } from "@/shared/ui/workspace";

import { analyticsHref, analyticsSorts, type AnalyticsLocation } from "./location";
import { AnalyticsDates, formatMetric, MetricDelta } from "./metrics";
import styles from "./analytics.module.scss";

export const publicationMetrics = [
  { key: "views", label: "Просмотры" },
  { key: "watchSeconds", label: "Время просмотра" },
  { key: "averageWatchSeconds", label: "Средняя длительность" },
  { key: "likes", label: "Лайки" },
  { key: "dislikes", label: "Дизлайки" },
  { key: "comments", label: "Комментарии" },
] as const;

export const publicationType = { Video: "Видео", Short: "Shorts" };

export function PublicationThumbnail({ userId, publication }: { userId: string; publication: PublicationAnalytics }) {
  const { src } = useStudioThumbnail(userId, publication.id, publication.thumbnailUrl);
  const Icon = publication.contentType === "Short" ? Smartphone : Film;

  return <span aria-hidden="true" className={styles.thumbnail}>
    {src ? <img alt="" loading="lazy" src={src} /> : <Icon />}
  </span>;
}

export function ContentAnalyticsPanel({ userId, location, onChange }: {
  userId: string;
  location: AnalyticsLocation;
  onChange: (changes: Partial<AnalyticsLocation>) => void;
}) {
  const { period, contentType, page, sort } = location;
  const query = useQuery(contentAnalyticsOptions(userId, period, { contentType, page, sort }));
  const data = query.data;

  return (
    <>
      <section className={styles.panel} aria-labelledby="formats-heading">
        <header className={styles.panelHeading}>
          <div><h2 id="formats-heading">Видео и Shorts</h2><p>Результаты опубликованного контента по форматам.</p></div>
          {data && <AnalyticsDates range={data} />}
        </header>
        {query.isPending ? <WorkspaceLoading label="Загрузка метрик по форматам" rows={2} /> : !data || query.isError ? (
          <WorkspaceError error={query.error} onRetry={() => void query.refetch()} />
        ) : !data.totalCount && !contentType ? (
          <p className={styles.empty}>Когда появятся публикации, здесь будут показатели по форматам.</p>
        ) : (
          <div className={styles.formats}>
            {data.formats.map(({ contentType: type, current, previous }) => (
              <article className={styles.format} key={type}>
                <h3>{type === "Short" ? <Smartphone aria-hidden="true" /> : <Film aria-hidden="true" />}{publicationType[type]}</h3>
                <dl>
                  {publicationMetrics.map(({ key, label }) => (
                    <div key={key}>
                      <dt>{label}</dt>
                      <dd>{formatMetric(key, current[key])}<MetricDelta current={current[key]} metric={key} previous={previous?.[key]} /></dd>
                    </div>
                  ))}
                </dl>
              </article>
            ))}
          </div>
        )}
      </section>
      <section className={styles.panel} aria-labelledby="ranking-heading">
        <header className={styles.panelHeading}>
          <div><h2 id="ranking-heading">Эффективность публикаций</h2><p>Откройте публикацию, чтобы увидеть её динамику.</p></div>
          <div className={styles.filters}>
            <select aria-label="Формат публикации" value={contentType ?? ""}
              onChange={(event) => {
                const value = event.target.value;
                onChange({ contentType: value === "Video" || value === "Short" ? value : undefined, page: 1 });
              }}>
              <option value="">Все форматы</option>
              <option value="Video">Видео</option>
              <option value="Short">Shorts</option>
            </select>
            <select aria-label="Сортировка публикаций" value={sort} onChange={(event) => {
              const value = analyticsSorts.find((option) => option.value === event.target.value)?.value;
              if (value) onChange({ sort: value, page: 1 });
            }}>
              {analyticsSorts.map(({ value, label }) => <option key={value} value={value}>{label}</option>)}
            </select>
          </div>
        </header>
        {query.isPending ? <WorkspaceLoading label="Загрузка публикаций" /> : !data || query.isError ? null : data.items.length === 0 ? (
          <p className={styles.empty}>Нет опубликованного контента в выбранном формате.</p>
        ) : (
          <>
            <ol className={styles.ranking} start={(data.page - 1) * 12 + 1}>
              {data.items.map((publication) => (
                <li className={styles.rankingRow} key={publication.id}>
                  <Link {...videoCardHover(publication.id, styles.publication)} href={analyticsHref({ ...location, video: publication.id })}>
                    <PublicationThumbnail publication={publication} userId={userId} />
                    <span><strong>{publication.title}</strong><small>{publicationType[publication.contentType]} · {date.format(new Date(publication.publishedAt))}</small></span>
                  </Link>
                  <dl className={styles.publicationMetrics}>
                    {publicationMetrics.map(({ key, label }) => <div key={key}><dt>{label}</dt><dd>{formatMetric(key, publication.metrics[key])}</dd></div>)}
                  </dl>
                </li>
              ))}
            </ol>
            {data.totalPages > 1 && <div className={styles.pagination}>
              <button type="button" aria-label="Предыдущая страница" disabled={data.page <= 1} onClick={() => onChange({ page: data.page - 1 })}><ChevronLeft /></button>
              <span>Страница {data.page} из {data.totalPages}</span>
              <button type="button" aria-label="Следующая страница" disabled={data.page >= data.totalPages} onClick={() => onChange({ page: data.page + 1 })}><ChevronRight /></button>
            </div>}
            <p className={styles.note}>Лайки и дизлайки учитывают сохранившиеся реакции по дате последнего изменения. Комментарии учитываются по дате создания.</p>
          </>
        )}
      </section>
    </>
  );
}
