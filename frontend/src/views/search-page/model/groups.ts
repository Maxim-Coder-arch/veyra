import type { SearchResponse, SearchType } from "@/features/search";

export const groupSizes = { videos: 3, shorts: 7, categories: 2, channels: 1 } as const;

type Section = keyof typeof groupSizes;
type Items = { [K in Section]: SearchResponse[K]["items"] };
export type SearchGroup = { [K in Section]: { kind: K; items: Items[K] } }[Section];

export function groupResults(response: SearchResponse, types?: readonly SearchType[]): SearchGroup[] {
  const has = (type: SearchType) => !types || types.includes(type);
  const items = {
    videos: has("Video") ? response.videos.items : [],
    shorts: has("Short") ? response.shorts.items : [],
    categories: has("Category") ? response.categories.items : [],
    channels: has("Channel") ? response.channels.items : [],
  };
  const cycles = Math.max(...Object.entries(items).map(([key, rows]) =>
    Math.ceil(rows.length / groupSizes[key as Section])));
  const groups: SearchGroup[] = [];

  for (let cycle = 0; cycle < cycles; cycle++) {
    function batch<T>(rows: T[], size: number) {
      return rows.slice(cycle * size, (cycle + 1) * size);
    }
    const videos = batch(items.videos, groupSizes.videos);
    const shorts = batch(items.shorts, groupSizes.shorts);
    const categories = batch(items.categories, groupSizes.categories);
    const channels = batch(items.channels, groupSizes.channels);
    if (videos.length) groups.push({ kind: "videos", items: videos });
    if (shorts.length) groups.push({ kind: "shorts", items: shorts });
    if (categories.length) groups.push({ kind: "categories", items: categories });
    if (channels.length) groups.push({ kind: "channels", items: channels });
  }
  return groups;
}
