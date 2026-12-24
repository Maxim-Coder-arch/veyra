import assert from "node:assert/strict";
import test from "node:test";

import { cornerPoint, miniPlayerPoint, nearestCorner } from "../src/features/video-playback/mini-player-position.ts";
import { playerShortcut } from "../src/shared/ui/video-player/model/shortcuts.ts";

test("maps physical shortcuts for playback, relative seeking, volume and timeline positions", () => {
  const commands = {
    Space: { action: "play" }, KeyK: { action: "play" }, KeyM: { action: "mute" },
    KeyF: { action: "fullscreen" }, Escape: { action: "escape" },
    KeyJ: { action: "seekBy", value: -10 }, KeyL: { action: "seekBy", value: 10 },
    ArrowLeft: { action: "seekBy", value: -5 }, ArrowRight: { action: "seekBy", value: 5 },
    ArrowUp: { action: "volumeBy", value: 0.05 }, ArrowDown: { action: "volumeBy", value: -0.05 },
    Home: { action: "seekRatio", value: 0 }, End: { action: "seekRatio", value: 1 },
  };
  for (const [key, command] of Object.entries(commands)) assert.deepEqual(playerShortcut(key), command);
  for (let digit = 0; digit < 10; digit++) {
    assert.deepEqual(playerShortcut(`Digit${digit}`), { action: "seekRatio", value: digit / 10 });
  }
  assert.equal(playerShortcut("KeyA"), undefined);
});

test("clamps dragging and snaps to each available corner, including a narrow viewport", () => {
  const limits = { left: 12, top: 12, right: 952, bottom: 540 };
  assert.deepEqual(miniPlayerPoint({ x: -60, y: 999 }, limits), { x: 12, y: 540 });
  const corners = ["top-left", "top-right", "bottom-right", "bottom-left"] as const;
  for (const corner of corners) assert.equal(nearestCorner(cornerPoint(corner, limits), limits), corner);

  const mobile = { left: 12, top: 12, right: 12, bottom: 500 };
  assert.deepEqual(cornerPoint("bottom-right", mobile), { x: 12, y: 500 });
});
