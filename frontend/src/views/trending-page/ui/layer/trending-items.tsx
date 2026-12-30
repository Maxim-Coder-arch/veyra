import { TrendingCategoryCard } from "@/widgets/category-card";
import { DiscoveryVideoCardSkeleton, ShortCardSkeleton } from "@/entities/video";
import { DiscoveryVideoWithPreview, ShortWithPreview } from "@/features/video-playback/preview-card";
import type { TrendingType } from "@/shared/config/navigation/trending";
import { Skeleton } from "@/shared/ui/skeleton";

import type { TrendingItem } from "../../model/overview";
import styles from "../styles/trending-page.module.scss";
import { TrendingAuthorCard, TrendingViewChange } from "./trending-cards";

const grids = {
  videos: styles.videoGrid,
  shorts: styles.shortsGrid,
  authors: styles.authorGrid,
  categories: styles.categoryGrid,
};

const skeletons = {
  videos: DiscoveryVideoCardSkeleton,
  shorts: ShortCardSkeleton,
  authors: () => <Skeleton className={styles.authorSkeleton} />,
  categories: () => <Skeleton className={styles.categorySkeleton} />,
};

export function TrendingItemsSkeleton({ type }: { type: TrendingType }) {
  const Placeholder = skeletons[type];
  return <div aria-hidden="true" className={grids[type]}>
    {Array.from({ length: type === "shorts" ? 7 : 4 }, (_, index) => <Placeholder key={index} />)}
  </div>;
}

function TrendingItemCard({ type, item }: { type: TrendingType; item: TrendingItem }) {
  switch (type) {
    case "videos":
      return item.video ? <>
        <DiscoveryVideoWithPreview video={item.video} />
        <TrendingViewChange views={item.currentViews} previousViews={item.previousViews} />
      </> : null;
    case "shorts":
      return item.video && <ShortWithPreview video={item.video} />;
    case "authors":
      return item.channel && <TrendingAuthorCard channel={item.channel} netSubscribers={item.netSubscribers} />;
    case "categories":
      return item.category && <TrendingCategoryCard category={item.category} />;
  }
}

export function TrendingItems({ type, items }: { type: TrendingType; items: TrendingItem[] }) {
  return (
    <ul className={grids[type]}>
      {items.map((item) => <li key={item.entityId}><TrendingItemCard type={type} item={item} /></li>)}
    </ul>
  );
}
