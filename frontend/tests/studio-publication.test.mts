import assert from "node:assert/strict";
import test from "node:test";

import { canShareStudioVideo, studioPublicationState, studioWatchHref } from "../src/entities/video/studio/publication.ts";

test("private visibility does not make a published video a draft", () => {
  const privateVideo = { status: "Ready", visibility: "Private", isReadyForPlayback: true, publishedAt: "2026-12-01" } as const;
  assert.equal(studioPublicationState(privateVideo).label, "Опубликовано");
  assert.equal(canShareStudioVideo(privateVideo), false);
  assert.equal(studioPublicationState({ ...privateVideo, publishedAt: null }).label, "Готово к публикации");
});

test("only playable content opens a watch route and Shorts use their own route", () => {
  assert.equal(studioWatchHref({ id: "local id", contentType: "Short", isReadyForPlayback: true }), "/shorts/local%20id");
  assert.equal(studioWatchHref({ id: "id", contentType: "Video", isReadyForPlayback: false }), null);
  assert.equal(studioPublicationState({ status: "Failed", isReadyForPlayback: false }).tone, "error");
});
