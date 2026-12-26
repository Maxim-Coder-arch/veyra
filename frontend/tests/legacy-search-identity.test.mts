import assert from "node:assert/strict";
import test from "node:test";

import { searchVideos } from "../src/app/mocks/feed.ts";

test("finds demo publications by channel name when it differs from the account name", () => {
  const results = searchVideos("  ПОЛЕВЫЕ ЗАМЕТКИ  ");

  assert.ok(results.some((video) => video.title === "Выше облаков"));
  assert.ok(results.every((video) => video.author.channel === "Полевые заметки"));
  assert.deepEqual(searchVideos("Анна Волкова"), []);
});
