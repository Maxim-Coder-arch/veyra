import assert from "node:assert/strict";
import test from "node:test";
import { runInNewContext } from "node:vm";

import { defaultTheme, normalizeTheme, resolveTheme, themeBootstrapScript, themeOptions } from "../src/shared/model/appearance/themes.ts";

test("uses dark by default and offers exactly the two global identifiers", () => {
  assert.equal(defaultTheme, "dark");
  assert.deepEqual(themeOptions.map(({ value }) => value), ["dark", "light"]);
  assert.equal(normalizeTheme("light"), "light");
});

test("normalizes legacy and malformed preferences", () => {
  for (const value of ["graphite", "aurora", "midnight", "ocean", "violet", "ember", "system", "", null, {}, undefined]) {
    assert.equal(normalizeTheme(value), "dark");
  }
});

test("keeps the guest choice independent from the current or previous account", () => {
  assert.equal(resolveTheme("light", "dark", false), "light");
  assert.equal(resolveTheme("light", undefined, true), "dark");
  assert.equal(resolveTheme("light", "aurora", true), "dark");
  assert.equal(resolveTheme("dark", "light", true), "light");
  assert.equal(resolveTheme("dark", "light", false), "dark");
});

test("uses the stored guest choice before React loads", () => {
  for (const [saved, expected] of [["light", "light"], ["dark", "dark"], ["aurora", "dark"], [null, "dark"]]) {
    const dataset = { theme: defaultTheme };
    runInNewContext(themeBootstrapScript, {
      document: { documentElement: { dataset } },
      localStorage: { getItem: () => saved },
    });
    assert.equal(dataset.theme, expected);
  }

  const dataset = { theme: defaultTheme };
  runInNewContext(themeBootstrapScript, {
    document: { documentElement: { dataset } },
    localStorage: { getItem() { throw new Error("storage unavailable"); } },
  });
  assert.equal(dataset.theme, "dark");
});
