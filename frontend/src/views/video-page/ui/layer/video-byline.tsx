import { useQuery } from "@tanstack/react-query";

import { channelDirectoryOptions } from "@/entities/channel";
import type { VideoResponse } from "@/entities/video";
import { getPublicUser } from "@/shared/api/user-api";

import styles from "../styles/video-page.module.scss";

const numberFormat = new Intl.NumberFormat("ru");
const dateFormat = new Intl.DateTimeFormat("ru", { dateStyle: "long", timeZone: "UTC" });

export function VideoByline({ video, viewerId }: { video: VideoResponse; viewerId: string | null }) {
    const author = useQuery({
        queryKey: ["public-user", viewerId, video.authorId],
        queryFn: ({ signal }) => getPublicUser(video.authorId, signal),
        retry: false,
    });
    const channels = useQuery(channelDirectoryOptions(viewerId));
    const channel = channels.data?.find(({ userId }) => userId === video.authorId);
    const authorName = author.data?.displayName || author.data?.username;

    return (
        <div className={styles.byline}>
            {(channel || authorName) && (
                <div className={styles.publisher}>
                    <strong>{channel?.name || authorName}</strong>
                    {channel && (
                        <span>
                            @{channel.slug}
                            {authorName && authorName !== channel.name ? ` · ${authorName}` : ""}
                        </span>
                    )}
                </div>
            )}
            <p className={styles.meta}>
                <span>Просмотры: {numberFormat.format(video.viewsCount)}</span>
                <span aria-hidden="true">·</span>
                <time dateTime={video.createdAt}>{dateFormat.format(new Date(video.createdAt))}</time>
            </p>
        </div>
    );
}
