import assert from "node:assert/strict";
import test from "node:test";

import { contentEditorHref, contentHref, contentReturnHref, readContentFilters } from "../src/views/studio/content/content-location.ts";

test("round-trips filtering and pagination through studio editor links", () => {
  const params = new URLSearchParams({ page: "4", search: "  Север & море  ", status: "unpublished", visibility: "Private", contentType: "Short", sort: "views_desc" });
  const href = contentHref(readContentFilters(params));
  const editor = new URL(contentEditorHref("id", href), "https://veyra.test");
  assert.equal(editor.pathname, "/studio/content/id");
  assert.equal(contentReturnHref(editor.searchParams.get("from")), href);
  assert.match(href, /search=%D0/);
});

test("accepts dashboard status links, normalizes invalid filters and rejects external returns", () => {
  const parsed = readContentFilters(new URLSearchParams("status=processing&page=Infinity&sort=wrong&categoryId=bad"));
  assert.equal(parsed.page, 1);
  assert.equal(parsed.sort, "date_desc");
  assert.equal(parsed.categoryId, undefined);
  assert.equal(contentHref(parsed), "/studio/content?status=processing");
  assert.equal(contentReturnHref("//example.org/studio/content?search=test"), "/studio/content");
  assert.equal(contentReturnHref("/studio/content/other?search=test"), "/studio/content");
});
