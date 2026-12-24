import { useEffect } from "react";
import { AppState } from "react-native";
import type { VideoPlayer } from "expo-video";

import { sendViewProgress } from "@/entities/video/api/playback";
import { getSessionVersion } from "@/shared/api/http";

import { PlaybackProgress } from "./progress";

export function usePlaybackProgress(player: VideoPlayer, videoId: string, sessionId: string, expiresAt: number) {

  useEffect(() => {
    const progress = new PlaybackProgress();
    let active = AppState.currentState === "active";
    const version = getSessionVersion();
    let lastAttempt = -Infinity;
    const send = (seconds: number) => {
      lastAttempt = performance.now();
      return Date.now() < expiresAt && version === getSessionVersion()
        ? sendViewProgress(videoId, sessionId, seconds)
        : Promise.resolve();
    };
    const flush = () => {
      progress.sample(0, performance.now(), false);
      void progress.report(send, true);
    };
    const time = player.addListener("timeUpdate", ({ currentTime }) => {
      progress.sample(currentTime, performance.now(), active && player.playing && player.status === "readyToPlay");
      if (performance.now() - lastAttempt >= 10_000) void progress.report(send);
    });
    const playing = player.addListener("playingChange", ({ isPlaying }) => { if (!isPlaying) flush(); });
    const status = player.addListener("statusChange", ({ status: next }) => { if (next !== "readyToPlay") flush(); });
    const ended = player.addListener("playToEnd", flush);
    const app = AppState.addEventListener("change", (state) => {
      active = state === "active";
      if (!active) {
        player.pause();
        flush();
      }
    });

    return () => {
      time.remove();
      playing.remove();
      status.remove();
      ended.remove();
      app.remove();
      flush();
    };
  }, [player, videoId, sessionId, expiresAt]);
}
