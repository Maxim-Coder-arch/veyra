import { infiniteQueryOptions, queryOptions } from "@tanstack/react-query";

import { api } from "@/shared/api/http";

export type NotificationKind =
  | "NewVideo"
  | "CommentReply"
  | "Mention"
  | "NewSubscriber"
  | "PasswordChanged"
  | "EmailChanged";

export interface NotificationItem {
  id: string;
  kind: NotificationKind;
  createdAt: string;
  readAt: string | null;
  actorId: string | null;
  videoId: string | null;
  commentId: string | null;
  channelId: string | null;
}

interface NotificationPage {
  items: NotificationItem[];
  nextCursor: string | null;
  hasMore: boolean;
}

const root = "/api/users/me/notifications";
const refreshInterval = 30_000;

export const notificationKeys = {
  viewer: (userId: string) => ["notifications", userId] as const,
};

export const unreadNotificationsOptions = (userId: string) =>
  queryOptions({
    queryKey: [...notificationKeys.viewer(userId), "unread-count"],
    queryFn: async ({ signal }) =>
      (await api.get<{ count: number }>(`${root}/unread-count`, { signal })).data,
    refetchInterval: refreshInterval,
    refetchIntervalInBackground: false,
    refetchOnWindowFocus: true,
    retry: false,
  });

export const notificationsOptions = (userId: string) =>
  infiniteQueryOptions({
    queryKey: [...notificationKeys.viewer(userId), "inbox"],
    initialPageParam: null as string | null,
    queryFn: async ({ pageParam, signal }) =>
      (await api.get<NotificationPage>(root, {
        params: { cursor: pageParam ?? undefined, limit: 20 },
        signal,
      })).data,
    getNextPageParam: (lastPage) => lastPage.hasMore ? lastPage.nextCursor ?? undefined : undefined,
    refetchInterval: ({ state }) => (state.data?.pages.length ?? 0) <= 1 ? refreshInterval : false,
    refetchIntervalInBackground: false,
    refetchOnWindowFocus: true,
    retry: false,
  });

export async function readNotification(id: string) {
  await api.put(`${root}/read`, { ids: [id] });
}

export async function readAllNotifications() {
  await api.put(`${root}/read-all`);
}

export async function deleteNotification(id: string) {
  await api.delete(`${root}/${encodeURIComponent(id)}`);
}
