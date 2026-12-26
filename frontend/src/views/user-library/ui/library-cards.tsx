"use client";

import { useChannelImage } from "@/entities/channel";
import type { LibraryChannel } from "@/entities/user-library";
import { useWatchPoster } from "@/entities/video";
import { DiscoveryVideoWithPreview, ShortWithPreview } from "@/features/video-playback/preview-card";
import type { StudioVideo } from "@/entities/video/studio";
import { ChannelLink } from "@/shared/ui/channel-link";
import { getInitials } from "@/shared/lib/user-initials";

import type { ComponentProps } from "react";
import styles from "./user-library.module.scss";

const number = new Intl.NumberFormat("ru");
const date = new Intl.DateTimeFormat("ru", { dateStyle: "medium", timeZone: "UTC" });
type VideoCard = ComponentProps<typeof DiscoveryVideoWithPreview>["video"];

export function LibraryVideo({ video, short, viewerId, activity, progress }: {
  video: VideoCard;
  short: boolean;
  viewerId: string;
  activity?: { at: string; label?: string };
  progress?: { percent: number | null; seconds: number; completed: boolean };
}) {
  const poster = useWatchPoster(video.thumbnailUrl, viewerId);
  const Card = short ? ShortWithPreview : DiscoveryVideoWithPreview;
  const percent = progress?.completed ? 100 : progress?.percent;
  const rounded = percent == null ? null : Math.round(Math.max(0, Math.min(100, percent)));

  return (
    <li className={short ? styles.shortItem : styles.wideItem}>
      <Card quiet video={{ ...video, thumbnailUrl: poster }} />
      {(activity || progress) && <div className={styles.annotation}>
        {progress && (
          <>
            {rounded !== null && <progress aria-label={`Прогресс — ${video.title}`} max={100} value={rounded} />}
            <span>{progress.completed ? "Просмотрено" : rounded !== null
              ? `Просмотрено ${number.format(rounded)}%`
              : `Просмотрено ${number.format(progress.seconds)} с`}</span>
          </>
        )}
        {activity && <div className={styles.activity}>
          {activity.label && <span>{activity.label}</span>}
          <time dateTime={activity.at}>{date.format(new Date(activity.at))}</time>
        </div>}
      </div>}
    </li>
  );
}

export function LibraryPublication({ video, viewerId, channel }: {
  video: StudioVideo;
  viewerId: string;
  channel?: { id: string; name: string; avatarUrl: string | null };
}) {
  return <LibraryVideo short={video.contentType === "Short"} viewerId={viewerId} video={{
    videoId: video.id,
    title: video.title,
    thumbnailUrl: video.thumbnailUrl,
    viewsCount: video.viewsCount,
    channelName: channel?.name ?? "",
    channelId: channel?.id,
    channelAvatarUrl: channel?.avatarUrl ?? null,
  }} />;
}

export function LibrarySubscription({ channel }: { channel: LibraryChannel }) {
  const avatar = useChannelImage(channel.channelAvatarUrl);

  return (
    <li className={styles.wideItem}>
      <article className={styles.channel}>
        <ChannelLink channelId={channel.channelId} className={styles.avatar} label={channel.channelName}>
          {getInitials(channel.channelName, channel.channelSlug)}
          {avatar && <img alt="" decoding="async" key={avatar} loading="lazy"
            onError={(event) => { event.currentTarget.hidden = true; }} src={avatar} />}
        </ChannelLink>
        <div className={styles.channelCopy}>
          <h3><ChannelLink channelId={channel.channelId}>{channel.channelName}</ChannelLink></h3>
          <p>Подписчики · {number.format(channel.subscribersCount)}</p>
        </div>
      </article>
    </li>
  );
}
