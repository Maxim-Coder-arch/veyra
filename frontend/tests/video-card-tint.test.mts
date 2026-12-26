import assert from "node:assert/strict";
import test from "node:test";

import { videoCardTint } from "../src/entities/video/model/video-card-tint.ts";

test("keeps the same tint for a publication across renders and lists", () => {
  const id = "3a11d6f1-0f65-45dd-a6b8-640f89990467";
  const tint = videoCardTint(id);

  for (const other of ["4325a781-e015-4080-a15f-beb2d0b1c95d", "above-the-clouds", "blue-hour"]) {
    videoCardTint(other);
    assert.equal(videoCardTint(id), tint);
  }
});

test("distributes a sequence of publication IDs across the hover palette", () => {
  const colors = new Set(Array.from({ length: 64 }, (_, index) =>
    videoCardTint(`3a11d6f1-0f65-45dd-a6b8-${index.toString(16).padStart(12, "0")}`)));

  assert.equal(colors.size, 12);
});
