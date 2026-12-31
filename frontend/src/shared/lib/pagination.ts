interface CursorPage {
  hasMore?: boolean;
  nextCursor?: string | null;
}

type PageParam = string | { cursor: string } | null;

// Compare opaque tokens only within the current infinite query, including A → B → A.
export function nextCursor(page: CursorPage, used: readonly PageParam[]) {
  const token = page.nextCursor;
  if (page.hasMore === false || typeof token !== "string" || !token.trim()) return undefined;
  return used.some(value => (typeof value === "string" ? value : value?.cursor) === token)
    ? undefined : token;
}

export function nextPageNumber(page: { page: number; totalPages: number }, requested: number) {
  return page.page === requested && requested < page.totalPages ? requested + 1 : undefined;
}

export function uniqueItems<T>(pages: { items: T[] }[] | undefined, id: (item: T) => string) {
  const seen = new Set<string>();
  const items: T[] = [];
  for (const page of pages ?? []) {
    for (const item of page.items) {
      const key = id(item);
      if (seen.has(key)) continue;
      seen.add(key);
      items.push(item);
    }
  }
  return items;
}
