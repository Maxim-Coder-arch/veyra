import { memo } from "react";
import { DiscoveryVideoWithPreview, ShortWithPreview } from "@/features/video-playback/preview-card";
import { TrendingCategoryCard } from "@/widgets/category-card";
import { ChannelCatalogCard } from "@/widgets/channel-catalog-card";
import type { SearchGroup } from "../../model/groups";
import { ChannelResult } from "./channel-result";
import { CategoryResult } from "./category-result";
import styles from "../styles/search-page.module.scss";

interface GroupProps {
  group: SearchGroup;
  viewerId: string | null;
  catalogTerm?: string;
}

function Group({ group, viewerId, catalogTerm }: GroupProps) {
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
          {group.items.map(item => item.videos
            ? <TrendingCategoryCard key={item.id} category={{ ...item, videos: item.videos }}
                empty="В этой категории пока нет публичных видео." />
            : <CategoryResult hit={item} viewerId={viewerId} key={item.id} />)}
        </div>
      );
    case "channels": {
      const [hit] = group.items;
      return hit.publications
        ? <ChannelCatalogCard channel={{ ...hit, bannerUrl: hit.bannerUrl ?? null, publications: hit.publications }} />
        : <ChannelResult hit={hit} term={catalogTerm} />;
    }
  }
}

// Appending a cycle recreates the small group arrays, but not their cached hits.
export const ResultGroup = memo(Group, (before, after) =>
  before.viewerId === after.viewerId && before.catalogTerm === after.catalogTerm &&
  before.group.kind === after.group.kind &&
  before.group.items.length === after.group.items.length &&
  before.group.items.every((item, index) => item === after.group.items[index]));
