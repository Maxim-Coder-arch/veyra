import assert from "node:assert/strict";
import test from "node:test";

import type { NotificationItem } from "../src/entities/notification/index.ts";
import { notificationTarget } from "../src/widgets/notification-center/model/notification-target.ts";

const item = {
  id: "notification-id",
  kind: "NewVideo",
  createdAt: "2026-07-24T11:00:00Z",
  readAt: null,
  actorId: "actor-id",
  videoId: null,
  commentId: null,
  channelId: null,
} satisfies NotificationItem;

test("opens published videos and only requests a discussion for comment events", () => {
  assert.deepEqual(notificationTarget({ ...item, videoId: "video" }),
    { kind: "video", id: "video", discussion: false });

  for (const kind of ["CommentReply", "Mention"] as const) {
    assert.deepEqual(notificationTarget({ ...item, kind, videoId: "video", commentId: "comment" }),
      { kind: "video", id: "video", discussion: true });
    assert.deepEqual(notificationTarget({ ...item, kind, videoId: "video" }),
      { kind: "video", id: "video", discussion: false });
    assert.equal(notificationTarget({ ...item, kind, commentId: "comment" }), null);
  }
});

test("uses the supplied channel for subscriptions and never substitutes the actor ID", () => {
  const subscription = { ...item, kind: "NewSubscriber" } as const;

  assert.deepEqual(notificationTarget({ ...subscription, channelId: "recipient-channel" }),
    { kind: "channel", id: "recipient-channel" });
  assert.equal(notificationTarget(subscription), null);
  assert.equal(notificationTarget(item), null);
});

test("account events navigate to account settings without resource IDs", () => {
  assert.deepEqual(notificationTarget({ ...item, kind: "PasswordChanged" }), { kind: "account" });
  assert.deepEqual(notificationTarget({ ...item, kind: "EmailChanged" }), { kind: "account" });
});
