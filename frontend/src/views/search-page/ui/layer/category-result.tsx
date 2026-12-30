import { useQuery } from "@tanstack/react-query";
import type { Category } from "@/entities/category";
import { videoFeedOptions } from "@/entities/video";
import { CategoryCardSkeleton, TrendingCategoryCard } from "@/widgets/category-card";
import { useNearby } from "../../model/use-nearby";
import styles from "../styles/search-page.module.scss";

export function CategoryResult({ hit, viewerId }: { hit: Category; viewerId: string | null }) {
  const { ref, nearby } = useNearby();
  const videos = useQuery({
    ...videoFeedOptions({ categoryId: hit.id, source: "Search", contentType: "Video", limit: 4 }, viewerId),
    enabled: nearby,
    staleTime: 60_000,
    select: page => page.items.map(item => item.video),
  });

  return (
    <div className={styles.category} ref={ref}>
      {videos.isPending ? <CategoryCardSkeleton /> : (
        <TrendingCategoryCard category={{ ...hit, videos: videos.data ?? [] }}
          empty={videos.isError ? "Не удалось загрузить превью." : "В этой категории пока нет публичных видео."} />
      )}
      {videos.isError && <button type="button" className={styles.action} disabled={videos.isFetching}
        onClick={() => void videos.refetch()}>Повторить</button>}
    </div>
  );
}
