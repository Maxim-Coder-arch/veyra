"use client";

import { queryOptions, useQuery } from "@tanstack/react-query";

import { api } from "@/shared/api/http";
import { useObjectUrl } from "@/shared/lib/object-url";

export interface ChannelInfo {
  id: string;
  userId: string;
  name: string;
  slug: string;
  description: string | null;
  avatarUrl: string | null;
  bannerUrl: string | null;
}

export interface PublicChannel extends ChannelInfo {
  subscribersCount: number;
  videosCount: number;
  isSubscribedByCurrentUser: boolean;
}

export const publicChannelOptions = (channelId: string, viewerId: string | null) =>
  queryOptions({
    queryKey: ["public-channel", viewerId, channelId],
    queryFn: async ({ signal }) =>
      (await api.get<PublicChannel>(`/api/channel/${encodeURIComponent(channelId)}`, { signal })).data,
    staleTime: 30_000,
    retry: false,
  });

export interface ChannelStats {
  videosCount: number;
  totalViews: number;
  commentsCount: number;
  averageViews: number;
}

export type ChannelFields = Pick<ChannelInfo, "name" | "slug" | "description">;
export type ChannelImageKind = "avatar" | "banner";

export const channelKeys = {
  current: (userId: string) => ["studio", userId, "channel"] as const,
  stats: (userId: string) => ["studio", userId, "channel-stats"] as const,
};

export const channelOptions = (userId: string) =>
  queryOptions({
    queryKey: channelKeys.current(userId),
    queryFn: async ({ signal }) => (await api.get<ChannelInfo>("/api/channel/me", { signal })).data,
    enabled: Boolean(userId),
    staleTime: 30_000,
  });

export const statsOptions = (userId: string) =>
  queryOptions({
    queryKey: channelKeys.stats(userId),
    queryFn: async ({ signal }) => (await api.get<ChannelStats>("/api/channel/me/stats", { signal })).data,
    enabled: Boolean(userId),
  });

export function useChannelImage(url: string | null, viewerId: string | null = null) {
  const internal = url?.startsWith("/api/") ?? false;
  const image = useQuery({
    queryKey: ["channel-image", viewerId, url],
    queryFn: async ({ signal }) => (await api.get<Blob>(url!, { responseType: "blob", signal })).data,
    enabled: internal,
    staleTime: Infinity,
  });
  const objectUrl = useObjectUrl(image.data);
  return internal ? objectUrl : url;
}

interface ChannelSubscriptionResponse {
  channelId: string;
  isSubscribed: boolean;
  subscribersCount: number;
}

export async function setChannelSubscription(channelId: string, subscribed: boolean) {
  const path = `/api/channels/${encodeURIComponent(channelId)}/subscription`;
  const response = subscribed
    ? await api.post<ChannelSubscriptionResponse>(path)
    : await api.delete<ChannelSubscriptionResponse>(path);
  return response.data;
}

export { channelCatalogOptions, type CatalogChannel, type ChannelPublication } from "./api/catalog";
