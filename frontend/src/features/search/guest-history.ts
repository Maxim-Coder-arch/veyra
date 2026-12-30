import type { Suggestion } from "./contracts";

export function normalize(text: string) {
  return text.normalize("NFKC").trim().replace(/\s+/gu, " ").toLowerCase().replaceAll("ё", "е");
}

const key = "veyra-search-guest-v1";

function unique(values: unknown[]): string[] {
  const queries = new Map<string, string>();
  for (const value of values) {
    if (typeof value !== "string" || value.length > 160 || value.includes("\0")) continue;
    const id = normalize(value);
    if (/[\p{L}\p{N}]/u.test(id) && !queries.has(id)) queries.set(id, value);
    if (queries.size === 10) break;
  }
  return [...queries.values()];
}

export function createGuestHistory(storage: () => Storage) {
  let fallback: string[] | undefined;

  function read(): string[] {
    if (fallback) return fallback;
    try {
      const parsed: unknown = JSON.parse(storage().getItem(key) ?? "[]");
      return Array.isArray(parsed) ? unique(parsed) : [];
    } catch {
      return [];
    }
  }

  function write(values: string[]) {
    try {
      if (values.length) storage().setItem(key, JSON.stringify(values));
      else storage().removeItem(key);
      fallback = undefined;
    } catch {
      fallback = values;
    }
  }

  return {
    read,
    record: (query: string) => write(unique([query, ...read()])),
    remove: (id?: string) => write(id === undefined ? [] : read().filter(q => normalize(q) !== id)),
  };
}

export const guestHistory = createGuestHistory(() => window.localStorage);

export function guestSuggestions(history: string[], prefix: string, remote: Suggestion[]) {
  const items: Suggestion[] = history.filter(q => normalize(q).startsWith(prefix))
    .map(query => ({ query, source: "history", historyId: normalize(query) }));
  const seen = new Set(items.map(item => item.historyId));
  for (const item of remote) {
    const id = normalize(item.query);
    if ((item.source === "popular" || item.source === "title") && !seen.has(id)) {
      items.push(item);
      seen.add(id);
    }
  }
  return items.slice(0, 10);
}
