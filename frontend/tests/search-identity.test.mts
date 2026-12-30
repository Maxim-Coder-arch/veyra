import assert from "node:assert/strict";
import test from "node:test";

import { groupResults } from "../src/views/search-page/model/groups.ts";

test("search preserves channel identity independently of publication owner", () => {
  const channel = { id: "channel", name: "Полевые заметки" };
  const publication = {
    videoId: "video", title: "Выше облаков",
    channelId: channel.id, channelName: channel.name,
    authorId: "person", authorName: "Анна Волкова",
  };
  const groups = groupResults({
    total: 2,
    videos: { total: 1, items: [publication] },
    shorts: { total: 0, items: [] },
    channels: { total: 1, items: [channel] },
    categories: { total: 0, items: [] },
  });
  assert.deepEqual(groups, [
    { kind: "videos", items: [publication] },
    { kind: "channels", items: [channel] },
  ]);
});
