import { motionDuration } from "@/shared/config/motion";

import type { LoaderBar } from "./types";

const BAR_COUNT = 9;

const barOpacities = [0.3, 0.5, 0.7, 0.9, 1, 0.9, 0.7, 0.5, 0.3];

export const routeLoaderTiming = {
  minVisibleMs: 700,
} as const;

export const loaderWave = {
  restScale: 0.16,
  collapsedScale: 0.04,
  stagger: 0.05,
  height: 80,
  barWidth: 4,
  barGap: 8,
  cycle: motionDuration.slower,
} as const;

export const loaderBars: readonly LoaderBar[] = Array.from(
  { length: BAR_COUNT },
  (_, index) => ({
    id: index,
    peak: Math.sin((Math.PI * (index + 1)) / (BAR_COUNT + 1)),
    delay: index * loaderWave.stagger,
    opacity: barOpacities[index] ?? 1,
  }),
);
