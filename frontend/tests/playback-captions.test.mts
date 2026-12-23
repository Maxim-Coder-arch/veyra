import assert from "node:assert/strict";
import test from "node:test";

import { initialCaptionIndex } from "../src/shared/ui/video-player/model/captions.ts";

const tracks = [{ language: "en", default: true }, { language: "ru-RU" }, { language: "ru" }];

test("prioritizes the requested caption language and then a regional match", () => {
  assert.equal(initialCaptionIndex(tracks, { enabled: true, language: "RU" }), 2);
  assert.equal(initialCaptionIndex(tracks.slice(0, 2), { enabled: true, language: "ru" }), 1);
});

test("uses a default or first track when enabled and disables captions when unrequested", () => {
  assert.equal(initialCaptionIndex(tracks, { enabled: true, language: "de" }), 0);
  assert.equal(initialCaptionIndex(tracks.slice(1), { enabled: true, language: "de" }), 0);
  assert.equal(initialCaptionIndex(tracks, { enabled: false, language: "ru" }), -1);
  assert.equal(initialCaptionIndex([], { enabled: true, language: "ru" }), -1);
});
