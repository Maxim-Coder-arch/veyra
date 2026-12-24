import { motionDuration } from "@/shared/config/motion";

export const routeLoaderTiming = {
  showDelayMs: motionDuration.normal * 1000,
  failsafeMs: 15_000,
} as const;
