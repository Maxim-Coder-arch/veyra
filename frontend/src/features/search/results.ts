import { nextCursor } from "@/shared/lib/pagination";
import { infiniteQueryOptions } from "@tanstack/react-query";
import { searchApi } from "./api";
import type { SearchParameters } from "./parameters";

export const resultOptions = (viewer: string, query: string, filters: SearchParameters) =>
  infiniteQueryOptions({
    queryKey: ["search", "results", viewer, query, filters] as const,
    initialPageParam: null as string | null,
    queryFn: ({ signal, pageParam }) => searchApi.execute(query, filters, signal, pageParam),
    getNextPageParam: (page, _pages, _last, used) => nextCursor(page, used),
    // A fresh first page records activity. Only explicit searches should repeat it.
    staleTime: Infinity,
    retry: false,
    refetchOnWindowFocus: false,
    refetchOnReconnect: false,
  });
