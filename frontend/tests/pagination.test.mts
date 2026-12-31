import test from "node:test";
import assert from "node:assert/strict";
import { nextCursor, nextPageNumber, uniqueItems } from "../src/shared/lib/pagination.ts";

test("cursor feeds stop at missing, blank, exhausted and cyclic tokens", () => {
  for (const next of [undefined, null, "", " ", "a", "b"]) {
    assert.equal(nextCursor({ nextCursor: next }, [null, "a", "b"]), undefined);
  }
  assert.equal(nextCursor({ hasMore: false, nextCursor: "c" }, ["a"]), undefined);
  assert.equal(nextCursor({ nextCursor: "c" }, [null, "a"]), "c");
  assert.equal(nextCursor({ nextCursor: "a" }, [null, { cursor: "a" }]), undefined);
  assert.equal(nextCursor({ nextCursor: "a" }, [null]), "a");
});

test("numbered endpoints cannot loop when the server repeats a page", () => {
  const first = { page: 1, totalPages: 2 };
  assert.equal(nextPageNumber(first, 1), 2);
  assert.equal(nextPageNumber(first, 2), undefined);
  assert.equal(nextPageNumber({ ...first, page: 2 }, 2), undefined);
});

test("overlap preserves existing objects and order", () => {
  const first = { id: "1" };
  const rows = uniqueItems([{ items: [first, first] }, { items: [{ id: "1" }, { id: "2" }] }], row => row.id);
  assert.equal(rows[0], first);
  assert.deepEqual(rows.map(row => row.id), ["1", "2"]);
});
