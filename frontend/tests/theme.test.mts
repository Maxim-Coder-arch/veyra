import assert from "node:assert/strict";
import test from "node:test";
import { runInNewContext } from "node:vm";

import { usesLightPalette } from "../src/shared/config/navigation/index.ts";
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


test("enables light for discovery, the author catalog and every library section", () => {
  for (const pathname of ["/", "/feed", "/shorts", "/shorts/some-video", "/trending", "/authors",
    "/for-you", "/for-you/history", "/for-you/liked", "/for-you/subscriptions", "/for-you/commented", "/for-you/uploads"]) {
    assert.equal(usesLightPalette(pathname), true, pathname);
  }

  for (const pathname of ["/settings-preview", "/studio-preview", "/authors/legacy-id", "/channels-archive/channel-id", "/for-yourself", "/trending-info"]) {
    assert.equal(usesLightPalette(pathname), false, pathname);
  }
});

test("enables light on the public channel and its tabs", () => {
  for (const section of ["", "/videos", "/shorts", "/about"]) {
    assert.equal(usesLightPalette(`/channels/3a11d6f1-0f65-45dd-a6b8-640f89990467${section}`), true, section);
  }
});

test("enables light on the account profile", () => {
  assert.equal(usesLightPalette("/profile"), true);
  assert.equal(usesLightPalette("/profile/settings"), false);
});

test("enables light on settings and its sections", () => {
  for (const section of ["", "/account", "/privacy", "/notifications", "/preferences"]) {
    assert.equal(usesLightPalette(`/settings${section}`), true, section);
  }
});

test("enables light on regular video pages", () => {
  assert.equal(usesLightPalette("/video/3a11d6f1-0f65-45dd-a6b8-640f89990467"), true);
  assert.equal(usesLightPalette("/video-preview/3a11d6f1-0f65-45dd-a6b8-640f89990467"), false);
});

test("enables light on Studio and its nested routes", () => {
  for (const section of ["", "/content", "/content/upload", "/content/video-id", "/analytics", "/comments", "/settings"]) {
    assert.equal(usesLightPalette(`/studio${section}`), true, section);
  }
});
