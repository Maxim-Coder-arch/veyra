import assert from "node:assert/strict";
import test from "node:test";
import { groupResults } from "../src/views/search-page/model/groups.ts";

function results(video = 0, short = 0, category = 0, channel = 0) {
  function section(total: number) {
    return { total, items: Array.from({ length: total }, (_, id) => ({ id })) };
  }
  return {
    videos: section(video), shorts: section(short), categories: section(category),
    channels: section(channel), total: video + short + category + channel,
  };
}

test("cycles 3/7/2/1, skips exhausted lanes and preserves each ranking", () => {
  const response = results(8, 9, 2, 4);
  const groups = groupResults(response);
  assert.deepEqual(groups.map(g => g.kind + g.items.length), [
    "videos3", "shorts7", "categories2", "channels1",
    "videos3", "shorts2", "channels1", "videos2", "channels1", "channels1",
  ]);
  for (const kind of ["videos", "shorts", "categories", "channels"]) {
    assert.deepEqual(groups.filter(g => g.kind === kind).flatMap(g => g.items), response[kind].items);
  }
});

test("groups actual items rather than total counts and respects selected types", () => {
  const response = results(2, 7, 3, 1);
  response.categories.total = 500;
  assert.deepEqual(groupResults(response, ["Category"]).map(g => g.items.length), [2, 1]);
  assert.deepEqual(groupResults(response, ["Channel", "Short"]).map(g => g.kind), ["shorts", "channels"]);
  assert.deepEqual(groupResults(results()), []);
  assert.deepEqual(groupResults(results(0, 1)).map(g => g.kind), ["shorts"]);
});
