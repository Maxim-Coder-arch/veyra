import assert from "node:assert/strict";
import test from "node:test";

import { comparison } from "../src/views/studio/dashboard/analytics-model.ts";

test("reports absolute change but no percentage from a zero baseline", () => {
  assert.deepEqual(comparison(12, 0), { difference: 12, percent: null });
});

test("does not compare incomplete history and preserves the direction of net changes", () => {
  assert.equal(comparison(12, null), null);
  assert.equal(comparison(null, 0), null);
  assert.deepEqual(comparison(-2, -4), { difference: 2, percent: 0.5 });
  assert.deepEqual(comparison(2, 4), { difference: -2, percent: -0.5 });
});
