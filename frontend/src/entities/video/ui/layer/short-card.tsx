import { Play, UserRound } from "lucide-react";

import { ChannelLink } from "@/shared/ui/channel-link";

import { CardImage, DiscoveryCardFrame, DiscoveryPlaybackLink, type DiscoveryCardProps } from "./discovery-card-frame";
import styles from "../styles/discovery-card.module.scss";

export function ShortCard({ flatCaption, ...props }: DiscoveryCardProps & { flatCaption?: boolean }) {
  const { video, onActivate, preview } = props;
  const channelName = video.channelName.trim();

  return (
    <DiscoveryCardFrame {...props}>
      <div className={styles.shortThumbnail} onPointerEnter={preview?.onPointerEnter} onPointerLeave={preview?.onPointerLeave}>
        <Play aria-hidden="true" />
        <CardImage src={video.thumbnailUrl} />
        {preview?.content}
        <DiscoveryPlaybackLink className={styles.shortLink} href={`/shorts/${encodeURIComponent(video.videoId)}`}
          label={video.title} onActivate={onActivate} />
        <div className={styles.shortCopy} data-flat={flatCaption || undefined}>
          <h3 className={styles.title}>{video.title}</h3>
          {channelName && (
            <ChannelLink channelId={video.channelId} className={styles.shortAuthor}>
              <span className={styles.shortAvatar} aria-hidden="true">
                <UserRound /><CardImage src={video.channelAvatarUrl} />
              </span>
              <span className={styles.author}>{channelName}</span>
            </ChannelLink>
          )}
        </div>
      </div>
    </DiscoveryCardFrame>
  );
}
