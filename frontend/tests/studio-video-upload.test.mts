import assert from "node:assert/strict";
import { test } from "node:test";

import type { UploadSession } from "../src/features/studio-video-upload/api/upload-api";
import { validateVideoHeader, videoContentType, videoFingerprint } from "../src/features/studio-video-upload/model/file.ts";
import { remainingParts, uploadMultipart } from "../src/features/studio-video-upload/model/multipart.ts";
import { buildCreateUploadPayload, formatVideoDuration, shortDurationError } from "../src/features/studio-video-upload/model/upload-payload.ts";

function fixture(overrides: Partial<UploadSession> = {}): UploadSession {
  return {
    id: "session", videoId: "video", status: "Uploading", fileName: "video.mp4",
    contentType: "video/mp4", fileSize: 23, partSize: 4, totalParts: 6,
    createdAt: "2099-01-01T00:00:00Z", expiresAt: "2099-01-02T00:00:00Z",
    completedAt: null, uploadedParts: [], ...overrides,
  };
}

function harness(initial = fixture()) {
  const file = new File([new Uint8Array(initial.fileSize)], initial.fileName);
  const controller = new AbortController();
  const requested: number[][] = [];
  const bytes: number[] = [];
  const parts = new Map(initial.uploadedParts.map(({ partNumber, size }) => [partNumber, size]));
  const state = () => ({ ...initial, uploadedParts: Array.from(parts, ([partNumber, size]) => ({ partNumber, size })) });
  let active = 0;
  let peak = 0;
  let completions = 0;

  const options: Parameters<typeof uploadMultipart>[0] = {
    initial, file, signal: controller.signal,
    getState: async () => state(),
    getUrls: async (numbers) => {
      requested.push(numbers);
      return numbers.map((number) => ({ partNumber: number, url: String(number), expiresAt: initial.expiresAt }));
    },
    send: async (url, blob, progress) => {
      active += 1;
      peak = Math.max(peak, active);
      await new Promise((resolve) => setTimeout(resolve, 1));
      parts.set(Number(url), blob.size);
      progress(blob.size);
      active -= 1;
    },
    complete: async () => {
      completions += 1;
      assert.deepEqual(remainingParts(state()), []);
      return { ...state(), status: "Completed" };
    },
    onSession: () => undefined,
    onPhase: () => undefined,
    onProgress: (sent) => bytes.push(sent),
    retryable: () => false,
    wait: async () => undefined,
  };

  return { options, requested, bytes, parts, controller, state, peak: () => peak, completions: () => completions };
}

test("skips confirmed parts, replaces a part of the wrong size and uses at most four workers", async () => {
  const h = harness(fixture({ uploadedParts: [{ partNumber: 1, size: 4 }, { partNumber: 3, size: 2 }] }));
  assert.equal((await uploadMultipart(h.options)).status, "Completed");
  assert.deepEqual(h.requested, [[2, 3, 4, 5], [6]]);
  assert.equal(h.peak(), 4);
  assert.equal(h.parts.get(6), 3);
  assert.equal(h.bytes.at(-1), 23);
});

test("refreshes expired URLs and uses server state after a lost PUT response", async () => {
  const h = harness();
  const getUrls = h.options.getUrls;
  const send = h.options.send;
  const interrupted = new Error("PUT response lost");
  let expired = true;
  let lost = true;
  h.options.retryable = (error) => error === interrupted;
  h.options.getUrls = async (parts) => {
    const urls = await getUrls(parts);
    if (!expired) return urls;
    expired = false;
    return urls.map((url) => url.partNumber === 1 ? { ...url, expiresAt: "2000-01-01" } : url);
  };
  h.options.send = async (url, part, progress) => {
    await send(url, part, progress);
    if (url === "1" && lost) {
      lost = false;
      throw interrupted;
    }
  };

  assert.equal((await uploadMultipart(h.options)).status, "Completed");
  assert.deepEqual(h.requested, [[1, 2, 3, 4], [1, 5, 6]]);
  assert.equal(h.completions(), 1);
});

test("finishes confirmed or completing sessions after reload without the original File", async () => {
  const confirmed = harness(fixture({ totalParts: 2, fileSize: 7, uploadedParts: [
    { partNumber: 1, size: 4 }, { partNumber: 2, size: 3 },
  ] }));
  assert.equal((await uploadMultipart({ ...confirmed.options, file: null })).status, "Completed");
  assert.deepEqual(confirmed.requested, []);

  const running = harness(fixture({ status: "Completing" }));
  let checks = 0;
  running.options.complete = async () => { throw new Error("already completing"); };
  running.options.retryable = () => true;
  running.options.getState = async () => ({ ...running.state(), status: ++checks === 2 ? "Completed" : "Completing" });
  assert.equal((await uploadMultipart({ ...running.options, file: null })).status, "Completed");
  assert.deepEqual(running.requested, []);
});

test("preserves incomplete sessions without source and never writes expired sessions", async () => {
  const h = harness();
  assert.equal((await uploadMultipart({ ...h.options, file: null })).status, "Uploading");
  assert.equal((await uploadMultipart({ ...h.options, initial: fixture({ status: "Expired" }) })).status, "Expired");
  assert.deepEqual(h.requested, []);
  assert.equal(h.completions(), 0);
});

test("aborts pending transfers and never completes a cancelled attempt", async () => {
  const h = harness();
  h.options.send = async () => h.controller.abort();
  await assert.rejects(uploadMultipart(h.options), { name: "AbortError" });
  assert.equal(h.completions(), 0);
});

test("reports non-retryable storage errors and rejects an inconsistent server part plan", async () => {
  const h = harness();
  h.options.send = async () => { throw new Error("storage denied"); };
  await assert.rejects(uploadMultipart(h.options), /storage denied/);
  assert.equal(h.completions(), 0);
  assert.throws(() => remainingParts(fixture({ totalParts: 5 })), /план загрузки/);
});

test("matches the complete file content and enforces the supported formats", async () => {
  const abort = new AbortController();
  const first = new File(["abcd"], "sample.MOV");
  const second = new File(["abcf"], "sample.MOV");
  assert.equal(videoContentType(first), "video/quicktime");
  assert.throws(() => videoContentType(new File(["abcd"], "sample.exe")), /формате/);
  assert.throws(() => videoContentType(new File([], "sample.mp4")), /больше нуля/);
  assert.notEqual(await videoFingerprint(first, abort.signal), await videoFingerprint(second, abort.signal));
  assert.equal(await videoFingerprint(first, abort.signal), await videoFingerprint(first, abort.signal));
});


test("validates the video container header independently of browser MIME metadata", async () => {
  const valid = new File([new Uint8Array([0, 0, 0, 12]), "ftyp", "isom"], "example.mp4");
  await validateVideoHeader(valid, "video/mp4");
  await assert.rejects(validateVideoHeader(valid, "video/webm"), /видеоформат/);

  const webm = new File([new Uint8Array([0x1a, 0x45, 0xdf, 0xa3])], "example.webm");
  await validateVideoHeader(webm, "video/webm");
});

test("builds create-upload payloads with the selected content type and keeps the MIME type separate", () => {
  const common = {
    title: "Клип", categoryId: "category", visibility: "Private" as const,
    fileName: "clip.mp4", fileSize: 1024, mimeType: "video/mp4",
  };

  assert.deepEqual(buildCreateUploadPayload({ ...common, contentType: "Short" }), {
    ...common, contentType: "Short",
  });
  assert.deepEqual(buildCreateUploadPayload({ ...common, contentType: "Video" }), {
    ...common, contentType: "Video",
  });
});

test("blocks only Shorts whose duration is known to exceed 180 seconds", () => {
  assert.equal(shortDurationError(180, "Short"), null);
  assert.equal(shortDurationError(120, "Short"), null);
  assert.equal(shortDurationError(null, "Short"), null);
  assert.equal(shortDurationError(600, "Video"), null);
  assert.match(shortDurationError(181, "Short") ?? "", /180/);
  assert.match(shortDurationError(180.5, "Short") ?? "", /3:01/);
  assert.equal(formatVideoDuration(180), "3:00");
  assert.equal(formatVideoDuration(65), "1:05");
});
