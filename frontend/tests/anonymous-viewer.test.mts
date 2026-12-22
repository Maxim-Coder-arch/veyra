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
  useWindow(t, { sessionStorage, crypto: { randomUUID }, navigator: {} });
  const first = await newDocument();
  const ids = await Promise.all([first(null), first(null)]);
  assert.match(ids[0] ?? "", /^[0-9a-f-]{36}$/);
  assert.equal(ids[0], ids[1]);
  assert.equal(sessionStorage.getItem(storageKey), ids[0]);
  assert.equal(await (await newDocument())(null), ids[0]);

  const secondStorage = memoryStorage();
  Object.defineProperty(globalThis, "window", {
    value: { sessionStorage: secondStorage, crypto: { randomUUID }, navigator: {} },
    configurable: true,
  });
  assert.notEqual(await (await newDocument())(null), ids[0]);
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
