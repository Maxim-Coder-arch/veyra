"use client";

import { CloudUpload, Film, Link2, Pencil, Play, Trash2 } from "lucide-react";
import Link from "next/link";

import type { Category } from "@/entities/category";
import type { StudioVideo } from "@/entities/video/studio";
import { canShareStudioVideo, studioPublicationState, studioWatchHref, visibilityLabel } from "@/entities/video/studio/publication";
import { videoCardHover } from "@/entities/video";
import { useStudioThumbnail } from "@/entities/video/studio/use-studio-thumbnail";
import { workspace } from "@/shared/ui/workspace";

import styles from "./studio-video-table.module.scss";

const dateFormat = new Intl.DateTimeFormat("ru-RU", { dateStyle: "medium", timeZone: "UTC" });
const numberFormat = new Intl.NumberFormat("ru-RU");

function VideoThumbnail({ userId, video }: { userId: string; video: StudioVideo }) {
  const { src } = useStudioThumbnail(userId, video.id, video.thumbnailUrl);
  return (
    <span className={styles.thumbnail}>
      <Film aria-hidden="true" />
      {src && <img alt="" key={src} loading="lazy" src={src} onError={(event) => { event.currentTarget.hidden = true; }} />}
    </span>
  );
}

export function StudioVideoTable({ items, categories, userId, editHref, onDelete, onVisibility, onCopy }: {
  items: StudioVideo[];
  categories: readonly Category[];
  userId: string;
  editHref: (id: string) => string;
  onDelete: (video: StudioVideo) => void;
  onVisibility: (video: StudioVideo) => void;
  onCopy: (video: StudioVideo, href: string) => void;
}) {
  const categoryNames = new Map(categories.map(({ id, name }) => [id, name]));

  return (
    <div className={styles.container}>
      <table aria-label="Контент канала" className={styles.table} role="table">
        <thead>
          <tr role="row">
            <th scope="col">Материал</th>
            <th scope="col">Состояние</th>
            <th scope="col">Видимость</th>
            <th scope="col">Просмотры</th>
            <th scope="col">Действия</th>
          </tr>
        </thead>
        <tbody role="rowgroup">
          {items.map((video) => {
            const state = studioPublicationState(video);
            const watch = studioWatchHref(video);
            const date = video.publishedAt ? new Date(video.publishedAt) : null;
            const validDate = date !== null && Number.isFinite(date.getTime());
            const title = video.title.trim() || "Без названия";
            const visibility = visibilityLabel[video.visibility] ?? "Неизвестно";
            const activeUpload = video.status === "Uploading";

            return (
              <tr key={video.id} role="row">
                <th scope="row" role="rowheader">
                  <Link {...videoCardHover(video.id, styles.video)} href={editHref(video.id)}>
                    <VideoThumbnail userId={userId} video={video} />
                    <span className={styles.title}>
                      <strong>{title}</strong>
                      <small>{video.contentType === "Short" ? "Shorts" : "Видео"} · {categoryNames.get(video.categoryId) ?? "Без категории"}</small>
                    </span>
                  </Link>
                </th>
                <td role="cell">
                  <span className={styles.mobileLabel}>Состояние</span>
                  <span className={styles.stateDetails}>
                    <span className={styles.badge} data-tone={state.tone}>{state.label}</span>
                    {validDate && <time dateTime={video.publishedAt ?? undefined}>{dateFormat.format(date)}</time>}
                  </span>
                </td>
                <td role="cell">
                  <span className={styles.mobileLabel}>Видимость</span>
                  {watch ? <button aria-label={`Изменить видимость «${title}» (${visibility})`} className={styles.visibility}
                    onClick={() => onVisibility(video)} type="button">{visibility}</button> :
                    <span title="Видимость можно изменить после обработки">{visibility}</span>}
                </td>
                <td role="cell">
                  <span className={styles.mobileLabel}>Просмотры</span>
                  <span>{Number.isFinite(video.viewsCount) ? numberFormat.format(video.viewsCount) : "—"}</span>
                </td>
                <td role="cell">
                  <div className={styles.actions}>
                    <Link aria-label={`Редактировать «${title}»`} className={workspace.iconButton} href={editHref(video.id)} title="Редактировать">
                      <Pencil aria-hidden="true" />
                    </Link>
                    {watch && <Link aria-label={`Смотреть «${title}»`} className={workspace.iconButton} href={watch} title="Смотреть">
                      <Play aria-hidden="true" />
                    </Link>}
                    {watch && canShareStudioVideo(video) && (
                      <button aria-label={`Скопировать ссылку «${title}»`} className={workspace.iconButton}
                        onClick={() => onCopy(video, watch)} title="Скопировать ссылку" type="button">
                        <Link2 aria-hidden="true" />
                      </button>
                    )}
                    {activeUpload ? (
                      <Link aria-label={`Управлять загрузкой «${title}»`} className={workspace.iconButton} href="/studio/content/upload"
                        title="Управлять загрузкой"><CloudUpload aria-hidden="true" /></Link>
                    ) : (
                      <button aria-label={`Удалить «${title}»`} className={`${workspace.iconButton} ${styles.remove}`}
                        onClick={() => onDelete(video)} title="Удалить" type="button"><Trash2 aria-hidden="true" /></button>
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
