import assert from "node:assert/strict";
import test from "node:test";

import { formatTime, nativeQualities } from "../src/shared/ui/video-player/model/manifest.ts";

test("lists only advertised video resolutions and resolves variants against the session URL", () => {
  const master = "https://veyra.example/api/videos/video/playback/session/master.m3u8";
  const manifest = [
    "#EXTM3U",
    "#EXT-X-MEDIA:TYPE=AUDIO,URI=\"audio/playlist.m3u8\"",
    "#EXT-X-STREAM-INF:BANDWIDTH=2000000,RESOLUTION=1280x720",
    "720p/playlist.m3u8",
    "#EXT-X-STREAM-INF:BANDWIDTH=96000",
    "audio/playlist.m3u8",
    "#EXT-X-STREAM-INF:BANDWIDTH=750000,RESOLUTION=640x360,CODECS=\"avc1.4d001e,mp4a.40.2\"",
    "360p/playlist.m3u8",
    "#EXT-X-STREAM-INF:BANDWIDTH=200000,RESOLUTION=320x180",
    "data:invalid",
  ].join("\r\n");

  assert.deepEqual(nativeQualities(manifest, master), [
    { height: 360, url: new URL("360p/playlist.m3u8", master).href },
    { height: 720, url: new URL("720p/playlist.m3u8", master).href },
  ]);
});

test("handles a not-yet-known duration and formats videos longer than one hour", () => {
  assert.equal(formatTime(Number.NaN), "0:00");
  assert.equal(formatTime(3599.8), "59:59");
  assert.equal(formatTime(3605), "1:00:05");
});
