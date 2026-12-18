"use client";

import { useEffect, useRef } from "react";

import { sendViewProgress } from "@/entities/video";

import { ViewProgressAccumulator } from "./view-progress";

const PROGRESS_INTERVAL_MS = 10_000;

export function useViewProgress(videoId: string, sessionId: string | null, playing: boolean) {
  const accumulatorRef = useRef<ViewProgressAccumulator | null>(null);

  useEffect(() => {
    if (!sessionId) {
      return;
    }

    const accumulator = new ViewProgressAccumulator();
    accumulatorRef.current = accumulator;
    const report = (seconds: number | null) => {
      if (seconds === null) {
        return;
      }

      void sendViewProgress(videoId, { sessionId, watchedSeconds: seconds }).catch(() => undefined);
    };

    const timer = window.setInterval(() => {
      report(accumulator.takeReport());
    }, PROGRESS_INTERVAL_MS);

    return () => {
      window.clearInterval(timer);
      accumulatorRef.current = null;
      report(accumulator.finish());
    };
  }, [videoId, sessionId]);

  useEffect(() => {
    const accumulator = accumulatorRef.current;
    if (!accumulator || !sessionId) {
      return;
    }

    accumulator.setPlaying(playing);
    if (!playing) {
      const seconds = accumulator.finish();
      if (seconds !== null) {
        void sendViewProgress(videoId, { sessionId, watchedSeconds: seconds }).catch(() => undefined);
      }
    }
  }, [videoId, sessionId, playing]);
}
