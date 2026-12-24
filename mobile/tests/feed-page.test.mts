import assert from "node:assert/strict";
import test from "node:test";

import { nextFeedCursor, uniqueVideos } from "../src/entities/video/model/feed-page.ts";

test("uses the cursor and the original feed session on subsequent pages", () => {
  const first = { feedSessionId: "session", items: [], hasMore: true, nextCursor: "next" };
  assert.deepEqual(nextFeedCursor(first), { feedSessionId: "session", cursor: "next" });
  assert.equal(nextFeedCursor({ ...first, hasMore: false }), undefined);
  assert.equal(nextFeedCursor({ ...first, nextCursor: null }), undefined);
});

test("deduplicates across pages and sections while preserving the original order", () => {
  const videoIds = ["featured", "b", "c", "b", "a", "c"];
  assert.deepEqual(uniqueVideos(videoIds.map((videoId) => ({ videoId })), ["featured"])
    .map(({ videoId }) => videoId), ["b", "c", "a"]);
});
