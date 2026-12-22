import assert from "node:assert/strict";
import { randomUUID } from "node:crypto";
import { test, type TestContext } from "node:test";

const storageKey = "veyra-anonymous-viewer-id";

function useWindow(t: TestContext, browser: object) {
  Object.defineProperty(globalThis, "window", { value: browser, configurable: true });
  t.after(() => Reflect.deleteProperty(globalThis, "window"));
}

function memoryStorage(values = new Map<string, string>()) {
  return {
    getItem: (key: string) => values.get(key) ?? null,
    setItem: (key: string, value: string) => { values.set(key, value); },
  };
}

async function newDocument() {
  const url = new URL("../src/features/video-playback/anonymous-viewer.ts", import.meta.url);
  url.searchParams.set("document", randomUUID());
  return (await import(url.href)).getAnonymousViewerId as
    typeof import("../src/features/video-playback/anonymous-viewer.ts").getAnonymousViewerId;
}

test("creates one UUID and reuses it after reloading the same tab", async (t) => {
  const sessionStorage = memoryStorage();
  let navigationType = "navigate";
  useWindow(t, {
    sessionStorage,
    crypto: { randomUUID },
    navigator: {},
    performance: { getEntriesByType: () => [{ type: navigationType }] },
  });
  const first = await newDocument();
  const ids = await Promise.all([first(null), first(null)]);
  assert.match(ids[0] ?? "", /^[0-9a-f-]{36}$/);
  assert.equal(ids[0], ids[1]);
  assert.equal(sessionStorage.getItem(storageKey), ids[0]);
  navigationType = "reload";
  assert.equal(await (await newDocument())(null), ids[0]);

  const secondStorage = memoryStorage();
  Object.defineProperty(globalThis, "window", {
    value: { sessionStorage: secondStorage, crypto: { randomUUID }, navigator: {} },
    configurable: true,
  });
  assert.notEqual(await (await newDocument())(null), ids[0]);
});

const lockFailures = [
  ["missing", undefined],
  ["rejected", { request: () => Promise.reject(new Error("Web Locks request rejected")) }],
  ["throwing", { request: () => { throw new Error("Web Locks request failed"); } }],
] as const;

for (const [mode, locks] of lockFailures) {
  test(`replaces copied sessionStorage when Web Locks is ${mode}`, async (t) => {
    const sourceId = randomUUID();
    const sourceValues = new Map([[storageKey, sourceId]]);
    const sourceStorage = memoryStorage(sourceValues);
    const copiedStorage = memoryStorage(new Map(sourceValues));
    useWindow(t, {
      sessionStorage: copiedStorage,
      crypto: { randomUUID },
      navigator: { locks },
      performance: { getEntriesByType: () => [{ type: "navigate" }] },
    });

    const duplicate = await newDocument();
    const duplicateId = await duplicate(null);

    assert.match(duplicateId ?? "", /^[0-9a-f-]{36}$/);
    assert.notEqual(duplicateId, sourceId);
    assert.equal(copiedStorage.getItem(storageKey), duplicateId);
    assert.equal(sourceStorage.getItem(storageKey), sourceId);
    assert.equal(await duplicate(null), duplicateId);
  });
}

test("keeps the existing UUID on reload after Web Locks fails", async (t) => {
  const stored = randomUUID();
  useWindow(t, {
    sessionStorage: memoryStorage(new Map([[storageKey, stored]])),
    crypto: { randomUUID },
    navigator: { locks: { request: () => Promise.reject(new Error("Web Locks request rejected")) } },
    performance: { getEntriesByType: () => [{ type: "reload" }] },
  });

  assert.equal(await (await newDocument())(null), stored);
});

test("replaces a copied UUID when another tab holds its lock, even on reload", async (t) => {
  const stored = randomUUID();
  useWindow(t, {
    sessionStorage: memoryStorage(new Map([[storageKey, stored]])),
    crypto: { randomUUID },
    navigator: {
      locks: { request: async (_name: string, _options: object, callback: (lock: null) => void) => callback(null) },
    },
    performance: { getEntriesByType: () => [{ type: "reload" }] },
  });

  const replacement = await (await newDocument())(null);
  assert.match(replacement ?? "", /^[0-9a-f-]{36}$/);
  assert.notEqual(replacement, stored);
});

test("replaces an unverified UUID when navigation timing is missing", async (t) => {
  const stored = randomUUID();
  useWindow(t, {
    sessionStorage: memoryStorage(new Map([[storageKey, stored]])),
    crypto: { randomUUID },
    navigator: {},
  });

  const replacement = await (await newDocument())(null);
  assert.match(replacement ?? "", /^[0-9a-f-]{36}$/);
  assert.notEqual(replacement, stored);
});

test("signed-in requests do not read storage or generate an identifier", async (t) => {
  let accessed = false;
  useWindow(t, { get sessionStorage() { accessed = true; throw new Error("Unexpected access"); } });
  assert.equal(await (await newDocument())("signed-in-user"), undefined);
  assert.equal(accessed, false);
});

test("returns no identifier when storage is blocked or there is no browser", async (t) => {
  assert.equal(await (await newDocument())(null), undefined);
  useWindow(t, { get sessionStorage() { throw new Error("Storage unavailable"); } });
  assert.equal(await (await newDocument())(null), undefined);
});
