import type { NotificationItem } from "@/entities/notification";

type Target =
  | { kind: "video"; id: string; discussion: boolean }
  | { kind: "channel"; id: string }
  | { kind: "account" };

export function notificationTarget(item: NotificationItem): Target | null {
  switch (item.kind) {
    case "NewVideo":
    case "CommentReply":
    case "Mention":
      return item.videoId ? {
        kind: "video",
        id: item.videoId,
        discussion: Boolean(item.commentId) && item.kind !== "NewVideo",
      } : null;
    case "NewSubscriber":
      return item.channelId ? { kind: "channel", id: item.channelId } : null;
    case "PasswordChanged":
    case "EmailChanged":
      return { kind: "account" };
    default:
      return null;
  }
}
