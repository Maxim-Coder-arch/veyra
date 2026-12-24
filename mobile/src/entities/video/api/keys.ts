export const publicVideoKeys = {
  viewer: (viewer: string | null) => ["public-video", viewer] as const,
  home: (viewer: string | null) => [...publicVideoKeys.viewer(viewer), "home"] as const,
  watch: (viewer: string | null, id: string) => [...publicVideoKeys.viewer(viewer), "watch", id] as const,
  related: (viewer: string | null, id: string) => [...publicVideoKeys.viewer(viewer), "related", id] as const,
  channel: (viewer: string | null, id: string, type: string) => [...publicVideoKeys.viewer(viewer), "channel", id, type] as const,
  trending: ["trending-overview", "24h"] as const,
};
