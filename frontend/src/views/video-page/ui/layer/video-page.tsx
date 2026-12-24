"use client";

import { useInfiniteQuery, useQuery } from "@tanstack/react-query";
import { motion } from "framer-motion";
import Link from "next/link";

import { relatedVideosOptions, useWatchPoster, watchVideoOptions, type WatchPageResponse } from "@/entities/video";
import { VideoPlayback } from "@/features/video-playback";
import { ApiError } from "@/shared/api/http";
import { motionDuration, motionEase, motionOffset } from "@/shared/config/motion";
import { useAppReducedMotion } from "@/shared/model/appearance/use-app-reduced-motion";
import { useCurrentUser } from "@/shared/model/auth";
import { WatchComments } from "@/widgets/watch-comments";

import { WatchRelatedVideos } from "./watch-related-videos";
import { WatchVideoDetails } from "./watch-video-details";
import { VideoPageSkeleton } from "./video-page-skeleton";
import styles from "../styles/video-page.module.scss";

function WatchVideo({ page, viewerId }: { page: WatchPageResponse; viewerId: string | null }) {
    const { video } = page;
    const poster = useWatchPoster(video.thumbnailUrl, viewerId);
    const related = useInfiniteQuery(relatedVideosOptions(video.videoId, viewerId));
    const videos = Array.from(new Map(related.data?.pages.flatMap((page) => page.items)
      .filter((item) => item.videoId !== video.videoId)
      .map((item) => [item.videoId, item])).values());
    const nextVideoId = videos.find((item) => item.contentType === "Video")?.videoId;
    const reducedMotion = useAppReducedMotion();

    return (
        <article className={styles.page}>
            <div className={styles.player}>
                <VideoPlayback id={video.videoId} nextVideoId={nextVideoId} viewerId={viewerId} title={video.title} poster={poster} />
            </div>
            <motion.div
                animate={{ opacity: 1, y: 0 }}
                className={styles.information}
                initial={reducedMotion ? false : { opacity: 0, y: motionOffset.xs }}
                transition={{ duration: reducedMotion ? 0 : motionDuration.fast, ease: motionEase.out }}
            >
                <WatchVideoDetails page={page} viewerId={viewerId} />
                <WatchComments count={page.commentsCount} videoId={video.videoId} viewerId={viewerId} />
            </motion.div>
            <WatchRelatedVideos related={related} videos={videos} />
        </article>
    );
}

export function VideoPage({ id }: { id: string }) {
    const viewer = useCurrentUser();
    const viewerId = viewer.data?.id ?? null;
    const video = useQuery({
        ...watchVideoOptions(id.toLowerCase(), viewerId),
        enabled: !viewer.isPending,
    });

    if (video.isPending) return <VideoPageSkeleton />;
    if (!video.data && video.isError) {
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

    return video.data ? <WatchVideo key={JSON.stringify([viewerId, id])} page={video.data} viewerId={viewerId} /> : null;
}
