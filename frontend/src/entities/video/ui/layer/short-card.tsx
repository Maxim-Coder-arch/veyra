import { Play } from "lucide-react";

import { ChannelLink } from "@/shared/ui/channel-link";

import { CardImage, DiscoveryCardFrame, DiscoveryPlaybackLink, type DiscoveryCardProps } from "./discovery-card-frame";
import styles from "../styles/discovery-card.module.scss";

export function ShortCard({ flatCaption, ...props }: DiscoveryCardProps & { flatCaption?: boolean }) {
  const { video, onActivate, preview } = props;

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
          <p className={styles.author}><ChannelLink channelId={video.channelId}>{video.authorName || video.channelName}</ChannelLink></p>
        </div>
      </div>
    </DiscoveryCardFrame>
  );
}
