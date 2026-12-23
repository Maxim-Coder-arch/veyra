"use client";

import { Film, Pencil, Play, Trash2 } from "lucide-react";
import Link from "next/link";

import type { Category } from "@/entities/category";
import type { StudioVideo } from "@/entities/video/studio";
import { useStudioThumbnail } from "@/entities/video/studio/use-studio-thumbnail";
import { useCurrentUser } from "@/shared/model/auth";
import { workspace } from "@/shared/ui/workspace";

import styles from "./studio-video-table.module.scss";

const dateFormat = new Intl.DateTimeFormat("ru-RU", { dateStyle: "medium", timeZone: "UTC" });
const statusLabel = { Uploading: "Загрузка", Processing: "Обработка", Failed: "Ошибка", Ready: "Готово" };
const numberFormat = new Intl.NumberFormat("ru-RU");

function VideoThumbnail({ userId, video }: { userId: string; video: StudioVideo }) {
  const { src } = useStudioThumbnail(userId, video.id, video.thumbnailUrl);
  return (
    <span className={styles.thumbnail}>
      <Film aria-hidden="true" />
      {src && <img alt="" key={src} loading="lazy" src={src} onError={(event) => { event.currentTarget.setAttribute("data-unavailable", ""); }} />}
    </span>
  );
}

export function StudioVideoTable({ items, categories, onDelete }: {
  items: StudioVideo[];
  categories: Category[];
  onDelete?: (video: StudioVideo) => void;
}) {
  const userId = useCurrentUser().data?.id ?? "";
  const categoryNames = new Map(categories.map(({ id, name }) => [id, name]));

  return (
    <div className={styles.container}>
      <table aria-label="Видео канала" className={styles.table}>
        <thead>
          <tr>
            <th scope="col">Видео</th>
            <th scope="col">Публикация</th>
            <th scope="col">Категория</th>
            <th scope="col">Просмотры</th>
            <th scope="col">Действия</th>
          </tr>
        </thead>
        <tbody>
          {items.map((video) => {
            const editUrl = `/studio/content/${encodeURIComponent(video.id)}`;
            const date = video.publishedAt ? new Date(video.publishedAt) : null;

            return (
              <tr key={video.id}>
                <th scope="row">
                  <Link className={styles.video} href={editUrl}>
                    <VideoThumbnail userId={userId} video={video} />
                    <span className={styles.title}>
                      {video.title}
                      {video.contentType === "Short" && <span className={styles.badge}>Shorts</span>}
                    </span>
                  </Link>
                </th>
                <td>
                  <span className={styles.mobileLabel}>Дата публикации</span>
                  {date ? <time dateTime={video.publishedAt ?? undefined}>{dateFormat.format(date)}</time> : <span>Не опубликовано</span>}
                  {video.status && video.status !== "Ready" && <span className={styles.badge}>{statusLabel[video.status]}</span>}
                </td>
                <td>
                  <span className={styles.mobileLabel}>Категория</span>
                  <span>{categoryNames.get(video.categoryId) ?? "—"}</span>
                </td>
                <td>
                  <span className={styles.mobileLabel}>Просмотры</span>
                  <span>{numberFormat.format(video.viewsCount)}</span>
                </td>
                <td>
                  <div className={styles.actions}>
                    {video.isReadyForPlayback && (
                      <Link
                        aria-label={`Смотреть «${video.title}»`}
                        className={workspace.iconButton}
                        href={`/video/${encodeURIComponent(video.id)}`}
                        title="Смотреть видео"
                      >
                        <Play aria-hidden="true" />
                      </Link>
                    )}
                    <Link aria-label={`Редактировать «${video.title}»`} className={workspace.iconButton} href={editUrl} title="Редактировать">
                      <Pencil aria-hidden="true" />
                    </Link>
                    {onDelete && (
                      <button
                        aria-label={`Удалить «${video.title}»`}
                        className={`${workspace.iconButton} ${styles.remove}`}
                        onClick={() => onDelete(video)}
                        title="Удалить"
                        type="button"
                      >
                        <Trash2 aria-hidden="true" />
                      </button>
                    )}
                  </div>
                </td>
              </tr>
            );
          })}
        </tbody>
      </table>
    </div>
  );
}
