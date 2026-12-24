"use client";

import { useInfiniteQuery, useQuery } from "@tanstack/react-query";
import { usePathname } from "next/navigation";
import { useEffect, useMemo } from "react";

import { shortsFeedOptions, watchVideoOptions } from "@/entities/video";

export const SHORTS_VIDEO_STALE_MS = 20_000;

export function useShortsFeed(entryId: string | undefined, viewerId: string | null) {
  const pathname = usePathname();
  const feed = useInfiniteQuery(shortsFeedOptions(viewerId));
  const loaded = useMemo(() => [...new Set(feed.data?.pages.flatMap(({ items }) =>
    items.filter(({ video }) => video.contentType === "Short").map(({ video }) => video.videoId.toLowerCase())) ?? [])],
  [feed.data]);
  const direct = useQuery({
    ...watchVideoOptions(entryId ?? "", viewerId),
    enabled: Boolean(entryId && !loaded.includes(entryId)),
    staleTime: SHORTS_VIDEO_STALE_MS,
  });
  const ids = entryId && direct.data?.video.contentType === "Short" && !loaded.includes(entryId)
    ? [entryId, ...loaded]
    : loaded;
  const pathId = pathname.split("/")[2]?.toLowerCase();
  const activeId = pathId ?? ids[0];
  const index = activeId ? ids.indexOf(activeId) : -1;
  const nextId = ids[index + 1];
  const { fetchNextPage, hasNextPage, isFetching, isFetchNextPageError } = feed;

  useEffect(() => {
    if (ids.length - index <= 2 && hasNextPage && !isFetching && !isFetchNextPageError) {
      void fetchNextPage({ cancelRefetch: false });
    }
  }, [activeId, fetchNextPage, hasNextPage, ids.length, index, isFetching, isFetchNextPageError]);

  function move(direction: -1 | 1) {
    const currentId = window.location.pathname.split("/")[2]?.toLowerCase();
    const currentIndex = currentId ? ids.indexOf(currentId) : 0;
    const target = ids[currentIndex + direction];
    if (target) {
      window.history.replaceState(null, "", `/shorts/${encodeURIComponent(target)}`);
    } else if (direction === 1 && hasNextPage && !isFetching) {
      void fetchNextPage({ cancelRefetch: false });
    }
  }

  return { activeId, nextId, hasPrevious: index > 0, feed, move };
}
