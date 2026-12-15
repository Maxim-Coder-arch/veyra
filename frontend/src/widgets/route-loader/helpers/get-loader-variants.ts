import { motionDuration, motionEase, motionOffset } from "@/shared/config/motion";

import { loaderWave } from "../models/loader.data";
import type { LoaderBar, LoaderVariantSet } from "../models/types";

const fullMotionVariants: LoaderVariantSet = {
  overlay: {
    hidden: { y: "100%" },
    visible: {
      y: "0%",
      transition: { duration: motionDuration.medium, ease: motionEase.smooth },
    },
    exit: {
      y: "-100%",
      pointerEvents: "none",
      transition: {
        duration: motionDuration.slow,
        ease: motionEase.smooth,
        delay: motionDuration.fast,
      },
    },
  },

  bar: {
    hidden: { scaleY: loaderWave.restScale },
    visible: (bar: LoaderBar) => ({
      scaleY: [loaderWave.restScale, bar.peak, loaderWave.restScale],
      transition: {
        duration: loaderWave.cycle,
        ease: motionEase.inOut,
        repeat: Infinity,
        delay: bar.delay,
      },
    }),
    exit: {
      scaleY: loaderWave.collapsedScale,
      transition: { duration: motionDuration.fast, ease: motionEase.in },
    },
  },

  label: {
    hidden: { opacity: 0, y: motionOffset.sm },
    visible: {
      opacity: 1,
      y: 0,
      transition: {
        duration: motionDuration.medium,
        ease: motionEase.smooth,
        delay: motionDuration.normal,
      },
    },
    exit: { opacity: 0, transition: { duration: motionDuration.fast } },
  },
};

const reducedMotionVariants: LoaderVariantSet = {
  overlay: {
    hidden: { opacity: 0 },
    visible: { opacity: 1, transition: { duration: motionDuration.normal } },
    exit: {
      opacity: 0,
      pointerEvents: "none",
      transition: { duration: motionDuration.normal },
    },
  },

  bar: {
    hidden: { scaleY: loaderWave.restScale },
    visible: (bar: LoaderBar) => ({ scaleY: bar.peak }),
    exit: { scaleY: loaderWave.restScale },
  },

  label: {
    hidden: { opacity: 0 },
    visible: { opacity: 1 },
    exit: { opacity: 0 },
  },
};

export function getLoaderVariants(reducedMotion: boolean) {
  return reducedMotion ? reducedMotionVariants : fullMotionVariants;
}