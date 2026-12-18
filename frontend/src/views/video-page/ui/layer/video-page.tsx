"use client";

import { useQuery } from "@tanstack/react-query";
import Link from "next/link";

import { useWatchPoster, watchVideoOptions, type VideoResponse } from "@/entities/video";
import { VideoPlayback } from "@/features/video-playback";
import { ApiError } from "@/shared/api/http";
import { useCurrentUser } from "@/shared/model/auth";

import { VideoByline } from "./video-byline";
import { VideoPageSkeleton } from "./video-page-skeleton";
import styles from "../styles/video-page.module.scss";

function WatchVideo({ video, viewerId }: { video: VideoResponse; viewerId: string | null }) {
    const poster = useWatchPoster(video.thumbnailUrl, viewerId);

    return (
        <article className={styles.page}>
            <VideoPlayback id={video.id} viewerId={viewerId} title={video.title} poster={poster} />
            <div className={styles.details}>
                <h1 className={styles.title}>{video.title}</h1>
                <VideoByline video={video} viewerId={viewerId} />
                {video.description && <p className={styles.description}>{video.description}</p>}
            </div>
        </article>
    );
}

export function VideoPage({ id }: { id: string }) {
    const viewer = useCurrentUser();
    const viewerId = viewer.data?.id ?? null;
    const video = useQuery({
        ...watchVideoOptions(id, viewerId),
        enabled: !viewer.isPending,
    });

    if (video.isPending) return <VideoPageSkeleton />;
    if (video.isError) {
        const unavailable = video.error instanceof ApiError && [401, 403, 404].includes(video.error.status);

        return (
            <section className={styles.empty}>
                <h1 className={styles.title}>{unavailable ? "Видео недоступно" : "Не удалось открыть видео"}</h1>
                <p>{unavailable ? "Проверьте ссылку или вернитесь к просмотру других видео." : "Проверьте соединение и попробуйте снова."}</p>
                {unavailable
                    ? <Link href="/">На главную</Link>
                    : <button onClick={() => void video.refetch()} type="button">Повторить</button>}
            </section>
        );
    }

    return <WatchVideo key={JSON.stringify([viewerId, id])} video={video.data} viewerId={viewerId} />;
}
