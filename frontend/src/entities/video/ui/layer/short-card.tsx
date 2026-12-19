import { Play } from "lucide-react";

import { CardImage, DiscoveryCardFrame, type DiscoveryCardProps } from "./discovery-card-frame";
import styles from "../styles/discovery-card.module.scss";

export function ShortCard(props: DiscoveryCardProps) {
  const { video } = props;

  return (
    <DiscoveryCardFrame {...props} href={`/shorts/${encodeURIComponent(video.videoId)}`}>
      <div className={styles.shortThumbnail}>
        <Play aria-hidden="true" />
        <CardImage src={video.thumbnailUrl} />
        <div className={styles.shortCopy}>
          <h3 className={styles.title}>{video.title}</h3>
          <p className={styles.author}>{video.authorName || video.channelName}</p>
        </div>
      </div>
    </DiscoveryCardFrame>
  );
}
