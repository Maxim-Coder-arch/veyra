import assert from "node:assert/strict";
import test from "node:test";

import {
  FeedImpressionTracker,
  type FeedImpressionBatch,
} from "../src/features/feed-impressions/model/impression-tracker.ts";
import { ViewProgressAccumulator } from "../src/features/video-playback/view-progress.ts";

const wait = (ms: number) => new Promise((resolve) => setTimeout(resolve, ms));

test("records an impression once per video after it stays visible long enough", async () => {
  const batches: FeedImpressionBatch[] = [];
  const tracker = new FeedImpressionTracker(
    "session-1",
    async (batch) => {
      batches.push(batch);
    },
    { minVisibleMs: 20, flushIntervalMs: 0 },
  );

  tracker.setVisibility("video-1", 0, 0.4);
  await wait(30);
  assert.equal(batches.length, 0);

  tracker.setVisibility("video-1", 0, 0.5);
  tracker.setVisibility("video-2", 1, 0.9);
  await wait(10);
  tracker.setVisibility("video-2", 1, 0.1);
  await wait(30);
  await tracker.flush();
  assert.deepEqual(batches, [{ feedSessionId: "session-1", items: [{ videoId: "video-1", position: 0 }] }]);

  tracker.setVisibility("video-1", 0, 1);
  await tracker.flush();
  await wait(30);
  assert.equal(batches.length, 1);
  tracker.dispose();
});

test("returns pending impressions to the queue when sending fails", async () => {
  let attempts = 0;
  const batches: FeedImpressionBatch[] = [];
  const errors: unknown[] = [];
  const tracker = new FeedImpressionTracker(
    "session-2",
    async (batch) => {
      attempts += 1;
      if (attempts === 1) {
        throw new Error("network");
      }
      batches.push(batch);
    },
    { minVisibleMs: 10, flushIntervalMs: 0, onError: (error) => errors.push(error) },
  );

  tracker.setVisibility("video-1", 0, 1);
  await wait(25);
  await tracker.flush();
  assert.equal(errors.length, 1);

  await tracker.flush();
  assert.deepEqual(batches, [{ feedSessionId: "session-2", items: [{ videoId: "video-1", position: 0 }] }]);
  tracker.dispose();
});

test("splits large batches by maxBatchSize", async () => {
  const batches: FeedImpressionBatch[] = [];
  const tracker = new FeedImpressionTracker(
    "session-3",
    async (batch) => {
      batches.push(batch);
    },
    { minVisibleMs: 10, flushIntervalMs: 0, maxBatchSize: 2 },
  );

  for (let index = 0; index < 5; index += 1) {
    tracker.setVisibility(`video-${index}`, index, 1);
  }
  await wait(25);
  await tracker.flush();

  assert.equal(batches.length, 3);
  assert.deepEqual(
    batches.map((batch) => batch.items.length),
    [2, 2, 1],
  );
  tracker.dispose();
});

test("flushes pending impressions when disposed", async () => {
  const batches: FeedImpressionBatch[] = [];
  const tracker = new FeedImpressionTracker(
    "session-4",
    async (batch) => {
      batches.push(batch);
    },
    { minVisibleMs: 10, flushIntervalMs: 0 },
  );

  tracker.setVisibility("video-1", 0, 1);
  await wait(25);
  assert.equal(batches.length, 0);

  await tracker.dispose();
  assert.deepEqual(batches, [{ feedSessionId: "session-4", items: [{ videoId: "video-1", position: 0 }] }]);
});

test("keeps pending impressions after a failed dispose and retries on the next flush", async () => {
  let attempts = 0;
  const batches: FeedImpressionBatch[] = [];
  const errors: unknown[] = [];
  const tracker = new FeedImpressionTracker(
    "session-5",
    async (batch) => {
      attempts += 1;
      if (attempts === 1) {
        throw new Error("network");
      }
      batches.push(batch);
    },
    { minVisibleMs: 10, flushIntervalMs: 0, onError: (error) => errors.push(error) },
  );

  tracker.setVisibility("video-1", 0, 1);
  await wait(25);
  await tracker.dispose();
  assert.equal(errors.length, 1);
  assert.equal(batches.length, 0);

  await tracker.flush();
  assert.deepEqual(batches, [{ feedSessionId: "session-5", items: [{ videoId: "video-1", position: 0 }] }]);
});

test("counts only playback time and reports at most once per ten seconds", () => {
  let now = 0;
  const accumulator = new ViewProgressAccumulator(() => now);

  accumulator.setPlaying(true);
  now = 9_000;
  assert.equal(accumulator.takeReport(), null);

  now = 10_000;
  assert.equal(accumulator.takeReport(), 10);
  assert.equal(accumulator.takeReport(), null);

  accumulator.setPlaying(false);
  now = 60_000;
  assert.equal(accumulator.takeReport(), null);

  accumulator.setPlaying(true);
  now = 65_000;
  assert.equal(accumulator.finish(), 15);
  assert.equal(accumulator.finish(), null);
});

test("does not report when playback was paused before any watch time", () => {
  let now = 0;
  const accumulator = new ViewProgressAccumulator(() => now);

  accumulator.setPlaying(false);
  now = 5_000;
  assert.equal(accumulator.finish(), null);

  accumulator.setPlaying(true);
  now = 8_000;
  accumulator.setPlaying(false);
  now = 20_000;
  assert.equal(accumulator.takeReport(), null);
});

test("flushes the same card's impression before sending a quick click", async () => {
  const events: unknown[] = [];
  const tracker = new FeedImpressionTracker(
    "home-session",
    async (batch) => { events.push(batch); },
    { flushIntervalMs: 0 },
  );

  await tracker.flush();
  await tracker.recordClick({ videoId: "short", position: 2 }, async (videoId) => {
    events.push({ clicked: videoId });
  });
  await tracker.dispose();

  assert.deepEqual(events, [
    { feedSessionId: "home-session", items: [{ videoId: "short", position: 2 }] },
    { clicked: "short" },
  ]);
});
