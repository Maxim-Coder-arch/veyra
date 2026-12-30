import assert from "node:assert/strict";
import test from "node:test";
import { createGuestHistory, guestSuggestions, normalize } from "../src/features/search/guest-history.ts";

test("guest history is bounded, keeps original spelling and survives reload", () => {
  let raw = "invalid json";
  const storage = () => ({
    getItem: () => raw,
    setItem: (_: string, value: string) => { raw = value; },
    removeItem: () => { raw = ""; },
  } as Storage);
  const history = createGuestHistory(storage);
  assert.deepEqual(history.read(), []);
  raw = JSON.stringify([null, "Ёлка", 45, "елка", "  ", "C#", "C++"]);
  assert.deepEqual(history.read(), ["Ёлка", "C#", "C++"]);
  history.remove();
  for (let i = 0; i < 12; i++) history.record("Game " + i);
  history.record("  GAME   5 ");
  const restored = createGuestHistory(storage);
  assert.equal(restored.read().length, 10);
  assert.equal(restored.read()[0], "  GAME   5 ");
  assert.equal(restored.read().at(-1), "Game 2");
  restored.remove(normalize("Game 5"));
  assert.equal(restored.read().length, 9);
  restored.remove();
  assert.deepEqual(restored.read(), []);
});

test("blocked storage falls back to memory and never imports account suggestions", () => {
  const history = createGuestHistory(() => { throw Error("blocked"); });
  history.record("C++");
  history.record("Ёлка");
  const items = guestSuggestions(history.read(), "ел", [
    { query: "елка", source: "popular" },
    { query: "елка песни", source: "popular" },
    { query: "Ёлка песни", source: "title" },
    { query: "Ёлка в лесу", source: "title" },
    { query: "елка личное", source: "history" },
  ]);
  assert.deepEqual(items.map(item => item.query), ["Ёлка", "елка песни", "Ёлка в лесу"]);
  history.remove(items[0].historyId!);
  assert.deepEqual(history.read(), ["C++"]);
});
