import { motionDuration } from "@/shared/config/motion";

export const routeLoaderTiming = {
  showDelayMs: motionDuration.normal * 1000,
  visibleMs: motionDuration.slow * 1000,
} as const;
