"use client";

import { useQuery } from "@tanstack/react-query";
import { ArrowLeft, Play } from "lucide-react";
import Link from "next/link";

import { categoriesOptions } from "@/entities/category";
import { studioVideoOptions } from "@/entities/video/studio";
import { VideoCoverEditor } from "@/features/studio-video/video-cover-editor";
import { VideoEditForm } from "@/features/studio-video/video-edit-form";
import { ApiError } from "@/shared/api/http";
import { useCurrentUser } from "@/shared/model/auth";
import { WorkspaceError, WorkspaceLoading, workspace } from "@/shared/ui/workspace";

export function StudioEditVideo({ id }: { id: string }) {
  const userId = useCurrentUser().data?.id ?? "";
  const video = useQuery(studioVideoOptions(userId, id));
  const categories = useQuery(categoriesOptions);

  return (
    <div className={workspace.page}>
      <header>
        <div className={workspace.actions}>
          <Link className={workspace.button} href="/studio/content"><ArrowLeft aria-hidden="true" /> К списку видео</Link>
          {video.data?.isReadyForPlayback && (
            <Link className={workspace.button} href={`/video/${encodeURIComponent(video.data.id)}`}>
              <Play aria-hidden="true" /> Смотреть видео
            </Link>
          )}
        </div>
        <h1>Редактирование видео</h1>
        {video.data && <p className={workspace.muted}>{video.data.title}</p>}
      </header>

      {video.data && <VideoCoverEditor userId={userId} videoId={video.data.id} />}

      {video.isPending || categories.isPending ? (
        <WorkspaceLoading label="Загрузка видео" rows={5} />
      ) : video.isError ? (
        video.error instanceof ApiError && video.error.status === 404
          ? <p className={workspace.state} role="status">Видео не найдено или уже удалено.</p>
          : <WorkspaceError error={video.error} onRetry={() => void video.refetch()} />
      ) : categories.isError ? (
        <WorkspaceError error={categories.error} onRetry={() => void categories.refetch()} />
      ) : (
        <VideoEditForm categories={categories.data} userId={userId} video={video.data} />
      )}
    </div>
  );
}
