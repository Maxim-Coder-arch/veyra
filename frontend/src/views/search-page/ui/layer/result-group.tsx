import { DiscoveryVideoWithPreview, ShortWithPreview } from "@/features/video-playback/preview-card";
import type { SearchGroup } from "../../model/groups";
import { ChannelResult } from "./channel-result";
import { CategoryResult } from "./category-result";
import styles from "../styles/search-page.module.scss";

interface GroupProps {
  group: SearchGroup;
  viewerId: string | null;
  catalogTerm?: string;
}

export function ResultGroup({ group, viewerId, catalogTerm }: GroupProps) {
  switch (group.kind) {
    case "videos":
      return (
        <ul className={styles.grid} aria-label="Видео">
          {group.items.map(video => (
            <li key={video.videoId}><DiscoveryVideoWithPreview video={video} /></li>
          ))}
        </ul>
      );
    case "shorts":
      return (
        <ul className={styles.shorts} aria-label="Shorts">
          {group.items.map(video => (
            <li key={video.videoId}><ShortWithPreview video={video} /></li>
          ))}
        </ul>
      );
    case "categories":
      return (
        <div className={styles.categories} role="group" aria-label="Категории">
          {group.items.map(item => <CategoryResult hit={item} viewerId={viewerId} key={item.id} />)}
        </div>
      );
    case "channels":
      return <ChannelResult hit={group.items[0]} term={catalogTerm} />;
  }
}
