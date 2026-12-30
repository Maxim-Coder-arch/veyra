import { useInfiniteQuery } from "@tanstack/react-query";
import { channelCatalogOptions } from "@/entities/channel";
import type { SearchResponse } from "@/features/search";
import { ChannelLink } from "@/shared/ui/channel-link";
import { ChannelCatalogCard, ChannelCatalogCardSkeleton } from "@/widgets/channel-catalog-card";
import { useNearby } from "../../model/use-nearby";
import styles from "../styles/search-page.module.scss";

type Hit = SearchResponse["channels"]["items"][number];

function useCatalogHit(term: string, id: string, enabled: boolean) {
  return useInfiniteQuery({
    ...channelCatalogOptions(term),
    enabled,
    retry: false,
    select: data => data.pages.flatMap(page => page.items).find(channel => channel.id === id),
  });
}

export function ChannelResult({ hit, term }: { hit: Hit; term?: string }) {
  const { ref, nearby } = useNearby();
  // Catalog uses literal matching. Fuzzy search hits can be missing from the shared page.
  const shared = useCatalogHit(term ?? "", hit.id, nearby && !!term);
  const fallback = useCatalogHit("@" + hit.slug, hit.id,
    nearby && (!term || (!shared.isPending && !shared.data)));
  const channel = shared.data ?? fallback.data;

  return (
    <div ref={ref}>
      {channel ? <ChannelCatalogCard channel={channel} />
        : !nearby || fallback.isPending ? <ChannelCatalogCardSkeleton />
        : <div className={styles.empty}>
            <ChannelLink channelId={hit.id} className={styles.link}>{hit.name}</ChannelLink>
            <span>Не удалось загрузить публикации канала.</span>
            <button type="button" className={styles.action} disabled={fallback.isFetching}
              onClick={() => void fallback.refetch()}>Повторить</button>
          </div>}
    </div>
  );
}
