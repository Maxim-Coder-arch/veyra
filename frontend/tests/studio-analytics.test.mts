import assert from "node:assert/strict";
import test from "node:test";

import { comparison } from "../src/entities/studio/analytics-format.ts";

test("reports absolute change but no percentage from a zero baseline", () => {
  assert.deepEqual(comparison(12, 0), { difference: 12, percent: null });
});

test("does not compare incomplete history and preserves the direction of net changes", () => {
  assert.equal(comparison(12, null), null);
  assert.equal(comparison(null, 0), null);
  assert.deepEqual(comparison(-2, -4), { difference: 2, percent: 0.5 });
  assert.deepEqual(comparison(2, 4), { difference: -2, percent: -0.5 });
});

import { analyticsHref, readAnalyticsLocation } from "../src/views/studio/analytics/location.ts";

test("shares tab, period and ranking controls through a canonical URL", () => {
  const filters = readAnalyticsLocation(new URLSearchParams("tab=content&period=90&sort=watch&contentType=Short&page=3"));
  assert.equal(analyticsHref(filters), "/studio/analytics?tab=content&period=90&sort=watch&contentType=Short&page=3");
  assert.equal(analyticsHref(readAnalyticsLocation(new URLSearchParams("tab=wrong&period=-1&page=Infinity&video=wrong"))), "/studio/analytics");
});
