import assert from "node:assert/strict";
import test from "node:test";

import { usesLightPalette } from "../src/shared/config/navigation/index.ts";
import {
  isTrendingPath, isTrendingType, readTrendingPeriod, trendingPath,
} from "../src/shared/config/navigation/trending.ts";

test("links to each ranking without losing the selected period", () => {
  for (const section of ["videos", "shorts", "authors", "categories"]) {
    assert.ok(isTrendingType(section));
    assert.equal(trendingPath(section, "7d"), `/trending/${section}?period=7d`);
    assert.equal(trendingPath(section, "24h"), `/trending/${section}`);
    assert.ok(usesLightPalette(trendingPath(section)));
  }

  assert.equal(trendingPath(undefined, "60m"), "/trending?period=60m");
  assert.equal(isTrendingType("constructor"), false);
  assert.equal(isTrendingType("unknown"), false);
  assert.equal(isTrendingPath("/trending-preview"), false);
});

test("accepts supported periods and defaults invalid URLs to 24 hours", () => {
  for (const period of ["24h", "60m", "7d"]) {
    assert.equal(readTrendingPeriod(period), period);
  }
  for (const period of [null, "", "1h", "30d"]) {
    assert.equal(readTrendingPeriod(period), "24h");
  }
});
