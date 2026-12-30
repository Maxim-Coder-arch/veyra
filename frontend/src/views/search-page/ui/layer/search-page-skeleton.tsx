import { DiscoveryVideoCardSkeleton, ShortCardSkeleton } from "@/entities/video";
import type { SearchType } from "@/features/search";
import { Skeleton } from "@/shared/ui/skeleton";
import { CategoryCardSkeleton } from "@/widgets/category-card";
import { ChannelCatalogCardSkeleton } from "@/widgets/channel-catalog-card";
import { groupSizes } from "../../model/groups";
import styles from "../styles/search-page.module.scss";

export function SearchPageSkeleton({ types }: { types?: SearchType[] }) {
  const has = (type: SearchType) => !types || types.includes(type);
  return (
    <section aria-busy="true" aria-label="Загрузка результатов поиска" className={styles.groups} role="status">
      <Skeleton className={styles.titlePlaceholder} />
      {has("Video") && <div className={styles.grid}>
        {Array.from({ length: groupSizes.videos }, (_, i) => <DiscoveryVideoCardSkeleton key={i} />)}
      </div>}
      {has("Short") && <div className={styles.shorts}>
        {Array.from({ length: groupSizes.shorts }, (_, i) => <ShortCardSkeleton key={i} />)}
      </div>}
      {has("Category") && <div className={styles.categories}>
        {Array.from({ length: groupSizes.categories }, (_, i) => <CategoryCardSkeleton key={i} />)}
      </div>}
      {has("Channel") && <ChannelCatalogCardSkeleton />}
    </section>
  );
}
