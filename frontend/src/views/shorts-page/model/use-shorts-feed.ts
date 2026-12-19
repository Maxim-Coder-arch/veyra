"use client";

import { useInfiniteQuery } from "@tanstack/react-query";
import { usePathname } from "next/navigation";
import { useEffect, useMemo } from "react";

import { shortsFeedOptions } from "@/entities/video";

export function useShortsFeed(entryId: string | undefined, viewerId: string | null) {
  const pathname = usePathname();
  const feed = useInfiniteQuery(shortsFeedOptions(viewerId));
  const ids = useMemo(() => {
    const loaded = [...new Set(feed.data?.pages.flatMap(({ items }) =>
      items.map(({ video }) => video.videoId.toLowerCase())) ?? [])];
    return entryId && !loaded.includes(entryId) ? [entryId, ...loaded] : loaded;
  }, [entryId, feed.data]);

  const pathId = pathname.split("/")[2]?.toLowerCase();
  const index = pathId ? ids.indexOf(pathId) : 0;
  const activeId = ids[index];
  const nextId = ids[index + 1];
  const { fetchNextPage, hasNextPage, isFetching, isFetchNextPageError } = feed;

  useEffect(() => {
    if (activeId && ids.length - index <= 2 && hasNextPage && !isFetching && !isFetchNextPageError) {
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
