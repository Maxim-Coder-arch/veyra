import assert from "node:assert/strict";
import test from "node:test";

import { defaultTheme, feedThemes, readStoredTheme } from "../src/shared/model/appearance/themes.ts";

test("restores canonical themes and migrates legacy or malformed storage to dark", () => {
  assert.deepEqual(Object.keys(feedThemes), ["dark", "light"]);
  assert.equal(defaultTheme, "dark");
  assert.equal(readStoredTheme({ theme: "light" }), "light");
  for (const state of [null, {}, ...["graphite", "aurora", "midnight", "ocean", "violet", "ember", "system"].map((theme) => ({ theme }))]) {
    assert.equal(readStoredTheme(state), "dark");
  }
});
