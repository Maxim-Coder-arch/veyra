"use client";

import { useQuery } from "@tanstack/react-query";
import { ArrowLeft, Play } from "lucide-react";
import Link from "next/link";
import { useState } from "react";

import { categoriesOptions } from "@/entities/category";
import { studioVideoOptions } from "@/entities/video/studio";
import { studioPublicationState, studioWatchHref, visibilityLabel } from "@/entities/video/studio/publication";
import { useUnsavedVideo } from "@/features/studio-video/use-unsaved-video";
import { VideoCoverEditor } from "@/features/studio-video/video-cover-editor";
import { VideoEditForm } from "@/features/studio-video/video-edit-form";
import { ApiError } from "@/shared/api/http";
import { useCurrentUser } from "@/shared/model/auth";
import { WorkspaceError, WorkspaceLoading, workspace } from "@/shared/ui/workspace";

import styles from "./content/studio-content.module.scss";

const date = new Intl.DateTimeFormat("ru", { dateStyle: "medium", timeZone: "UTC" });

export function StudioEditVideo({ id, backHref }: { id: string; backHref: string }) {
  const userId = useCurrentUser().data?.id ?? "";
  const [metadataDirty, setMetadataDirty] = useState(false);
  const [coverDirty, setCoverDirty] = useState(false);
  const video = useQuery({
    ...studioVideoOptions(userId, id),
    refetchInterval: ({ state }) => state.data?.status === "Uploading" || state.data?.status === "Processing" ? 12_000 : false,
    refetchIntervalInBackground: false,
  });
  const categories = useQuery(categoriesOptions);
  const item = video.data;
  const watch = item && studioWatchHref(item);
  const published = item?.publishedAt ? new Date(item.publishedAt) : null;

  useUnsavedVideo(metadataDirty || coverDirty);

  return (
    <div className={workspace.page}>
      <header>
        <div className={workspace.row}>
          <Link className={workspace.button} href={backHref}><ArrowLeft aria-hidden="true" /> К контенту</Link>
          {watch && <Link className={workspace.button} href={watch}><Play aria-hidden="true" /> Смотреть</Link>}
        </div>
        <h1>{item?.title || "Редактирование материала"}</h1>
        {item && <ul aria-label="Сведения о материале" className={styles.editorFacts}>
          <li>{item.contentType === "Short" ? "Shorts" : "Видео"}</li>
          <li>{studioPublicationState(item).label}</li>
          <li>{visibilityLabel[item.visibility]}</li>
          {published && Number.isFinite(published.getTime()) &&
            <li><time dateTime={item.publishedAt ?? undefined}>Опубликовано {date.format(published)}</time></li>}
        </ul>}
      </header>

      {video.isPending ? (
        <WorkspaceLoading label="Загрузка материала" rows={5} />
      ) : !item || (video.error instanceof ApiError && video.error.status === 404) ? (
        video.error instanceof ApiError && video.error.status === 404
          ? <p className={workspace.state} role="status">Материал не найден или уже удалён.</p>
          : <WorkspaceError error={video.error} onRetry={() => void video.refetch()} />
      ) : (
        <div className={styles.editorGrid}>
          <div className={styles.editorColumn}>
            {categories.isPending ? <WorkspaceLoading label="Загрузка категорий" /> : !categories.data ? (
              <WorkspaceError error={categories.error} onRetry={() => void categories.refetch()} />
            ) : <VideoEditForm categories={categories.data} key={item.id} onDirtyChange={setMetadataDirty}
              userId={userId} video={item} />}
          </div>
          <div className={styles.editorColumn}>
            <VideoCoverEditor onDirtyChange={setCoverDirty} userId={userId} videoId={item.id} />
          </div>
        </div>
      )}
    </div>
  );
}
