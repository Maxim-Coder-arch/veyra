import assert from "node:assert/strict";
import test from "node:test";

import { PlaybackProgress } from "../src/features/video-playback/progress.ts";

test("reports actual movement and ignores pause, seek and suspension", async () => {
  const meter = new PlaybackProgress();
  const values: number[] = [];
  const send = async (value: number) => { values.push(value); };
  meter.sample(0, 0, true);
  meter.sample(1, 1000, true);
  meter.sample(120, 1100, true);
  meter.sample(121, 2100, true);
  meter.sample(121, 2200, false);
  meter.sample(122, 20000, true);
  meter.sample(180, 70000, true);
  meter.sample(180, 71000, true);
  meter.sample(181, 72000, true);
  await meter.report(send);
  assert.deepEqual(values, []);
  await meter.report(send, true);
  await meter.report(send, true);
  assert.deepEqual(values, [3]);
});

test("normal reporting waits ten seconds and serializes the final flush", async () => {
  const meter = new PlaybackProgress();
  for (let second = 0; second <= 10; second++) meter.sample(second, second * 1000, true);
  let release!: () => void;
  const first = new Promise<void>((resolve) => { release = resolve; });
  const calls: number[] = [];
  const send = (value: number) => { calls.push(value); return value === 10 ? first : Promise.resolve(); };
  const report = meter.report(send);
  meter.sample(11, 11000, true);
  await meter.report(send, true);
  assert.deepEqual(calls, [10]);
  release();
  await report;
  await meter.report(send, true);
  assert.deepEqual(calls, [10, 11]);
});

test("retains the accumulated value after a transient network failure", async () => {
  const meter = new PlaybackProgress();
  meter.sample(0, 0, true);
  meter.sample(1, 1000, true);
  await meter.report(async () => { throw new Error("offline"); }, true);
  await meter.report(async (seconds) => assert.equal(seconds, 1), true);
  await meter.report(async () => assert.fail("successful reports must not be sent twice"), true);
});
