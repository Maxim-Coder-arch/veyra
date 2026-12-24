"use client";

import { useMutation, useQueryClient } from "@tanstack/react-query";

import {
  deleteNotification,
  notificationKeys,
  readAllNotifications,
  readNotification,
  type NotificationItem,
} from "@/entities/notification";
import { watchVideoOptions } from "@/entities/video";
import { channelPath, VIDEO_COMMENTS_ID } from "@/shared/config/navigation";
import { authKeys, type AuthUser } from "@/shared/model/auth";

import { notificationTarget } from "./notification-target";

export type NotificationAction =
  | { kind: "read" | "delete"; id: string }
  | { kind: "read-all" }
  | { kind: "open"; item: NotificationItem };

export function useNotificationActions(userId: string) {
  const client = useQueryClient();
  const isCurrentViewer = () => client.getQueryData<AuthUser | null>(authKeys.me)?.id === userId;

  return useMutation({
    mutationFn: async (action: NotificationAction) => {
      if (!isCurrentViewer()) return;

      if (action.kind === "read-all") {
        await readAllNotifications();
      } else if (action.kind === "read") {
        await readNotification(action.id);
      } else if (action.kind === "delete") {
        await deleteNotification(action.id);
      } else if (action.kind === "open") {
        const { item } = action;
        const target = notificationTarget(item);
        let href: string | undefined;

        if (target?.kind === "video") {
          const { video } = await client.fetchQuery({ ...watchVideoOptions(target.id, userId), staleTime: 30_000 });
          const path = video.contentType === "Short" ? "/shorts" : "/video";
          href = `${path}/${encodeURIComponent(target.id)}${target.discussion ? `#${VIDEO_COMMENTS_ID}` : ""}`;
        } else if (target?.kind === "channel") {
          href = channelPath(target.id);
        } else if (target?.kind === "account") {
          href = "/settings/account";
        }

        if (!isCurrentViewer()) return;
        if (!item.readAt) await readNotification(item.id);
        return isCurrentViewer() ? href : undefined;
      }
    },
    onSettled: async (_href, _error, action) => {
      if (isCurrentViewer() && (action.kind !== "open" || !action.item.readAt)) {
        await client.invalidateQueries({ queryKey: notificationKeys.viewer(userId) });
      }
    },
  });
}
