import { nextCursor } from "@/shared/lib/pagination";
import { infiniteQueryOptions } from "@tanstack/react-query";

import { api } from "@/shared/api/http";

import type { LibraryItems, LibraryPage } from "./model";

export type { LibraryChannel, LibraryItems } from "./model";

const PAGE_SIZE = 12;
function firstCursor(): string | null {
  return null;
}

export const librarySectionOptions = <Section extends keyof LibraryItems>(section: Section, viewerId: string) =>
  infiniteQueryOptions({
    queryKey: ["user-library", viewerId, section],
    initialPageParam: firstCursor(),
    queryFn: async ({ pageParam, signal }) =>
      (await api.get<LibraryPage<LibraryItems[Section]>>(`/api/users/me/library/${section}`, {
        params: { limit: PAGE_SIZE, cursor: pageParam ?? undefined },
        signal,
      })).data,
    getNextPageParam: (page, _pages, _last, used) => nextCursor(page, used),
  });
