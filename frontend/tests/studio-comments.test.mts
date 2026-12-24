import assert from "node:assert/strict";
import test from "node:test";

import { commentsHref, readCommentsLocation } from "../src/views/studio/comments/location.ts";

test("preserves a dashboard focus and combined discussion filters", () => {
  const id = "abcd1234-12ab-41ec-82ac-abcdef012345";
  const location = readCommentsLocation(new URLSearchParams({
    focus: id, search: "  обзор % ", status: "deleted", contentType: "Short", reply: "unanswered", sort: "old", page: "4",
  }));
  assert.deepEqual(location, { focus: id, search: "обзор %", contentType: "Short", status: "deleted", reply: "unanswered", sort: "old", page: 4 });
  assert.deepEqual(readCommentsLocation(new URLSearchParams(commentsHref(location).split("?")[1])), location);
  assert.equal(commentsHref(readCommentsLocation(new URLSearchParams({ focus: id }))), `/studio/comments?focus=${id}`);
});

test("rejects malformed focus and defaults invalid filters", () => {
  const invalid = readCommentsLocation(new URLSearchParams("focus=invalid&page=1000001&reply=pending&sort=likes&status=hidden&contentType=Stream"));
  assert.equal(commentsHref(invalid), "/studio/comments");
});
