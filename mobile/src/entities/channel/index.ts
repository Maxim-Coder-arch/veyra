import { queryOptions } from "@tanstack/react-query";

import { api } from "@/shared/api/http";

export interface ChannelInfo {
  id: string;
  userId: string;
  name: string;
  slug: string;
  description: string | null;
  avatarUrl: string | null;
  bannerUrl: string | null;
}

export interface ChannelStats {
  videosCount: number;
  totalViews: number;
  commentsCount: number;
  averageViews: number;
}

export type ChannelFields = Pick<ChannelInfo, "name" | "slug" | "description">;
export type ChannelImageKind = "avatar" | "banner";

export interface ChannelImageFile {
  uri: string;
  name: string;
  type: string;
  file?: Blob | File;
}

export const channelKeys = {
  current: (userId: string) => ["studio", userId, "channel"] as const,
  stats: (userId: string) => ["studio", userId, "channel-stats"] as const,
};

export const channelOptions = (userId: string) =>
  queryOptions({
    queryKey: channelKeys.current(userId),
    queryFn: async ({ signal }) =>
      (await api.get<ChannelInfo>("/api/channel/me", { signal })).data,
    enabled: Boolean(userId),
    staleTime: 30_000,
  });

export const statsOptions = (userId: string) =>
  queryOptions({
    queryKey: channelKeys.stats(userId),
    queryFn: async ({ signal }) =>
      (await api.get<ChannelStats>("/api/channel/me/stats", { signal })).data,
    enabled: Boolean(userId),
  });

export interface PublicChannel extends ChannelInfo {
  subscribersCount: number;
  videosCount: number;
  isSubscribedByCurrentUser: boolean;
}

export const publicChannelOptions = (viewer: string | null, id: string) => queryOptions({
  queryKey: ["public-channel", viewer, id],
  queryFn: async ({ signal }) =>
    (await api.get<PublicChannel>(`/api/channel/${encodeURIComponent(id)}`, { signal })).data,
});

interface SubscriptionResponse {
  channelId: string;
  isSubscribed: boolean;
  subscribersCount: number;
}

export async function writeSubscription(channelId: string, subscribed: boolean) {
  const path = `/api/channels/${encodeURIComponent(channelId)}/subscription`;
  return (subscribed ? await api.post<SubscriptionResponse>(path) : await api.delete<SubscriptionResponse>(path)).data;
}
