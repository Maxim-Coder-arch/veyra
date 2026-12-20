"use client";

import { useAnimate, type AnimationSequence } from "framer-motion";
import { useEffect, useState } from "react";

import { motionDuration, motionEase, motionOffset } from "@/shared/config/motion";
import { useAppReducedMotion } from "@/shared/model/appearance";

import { welcomeFrames } from "./frames";

const timing = {
  firstFrame: 1.15,
  frameStagger: 0.33,
  pullback: 4.7,
  message: 5.12,
  actions: 6.12,
};

const welcomeSequence = (initialLogoOffset: number): AnimationSequence => [
  ["[data-welcome-logo]",
    { opacity: [0, 1], scale: [0.96, 1] }, { at: 0.18, duration: motionDuration.ambient, ease: motionEase.smooth }],
  ["[data-welcome-brand]", { y: [initialLogoOffset, initialLogoOffset] }, { at: 0, duration: 0 }],
  ["[data-welcome-skip]", { opacity: [0, 1] }, { at: 0.55, duration: motionDuration.slow, ease: motionEase.out }],
  ...welcomeFrames.map(({ id, x, y }, index): AnimationSequence[number] => [
    `[data-welcome-frame="${id}"]`,
    { opacity: [0, 1], x: [x, 0], y: [y, 0], scale: [1.035, 1] },
    { at: timing.firstFrame + index * timing.frameStagger, duration: motionDuration.ambient, ease: motionEase.smooth },
  ]),
  ["[data-welcome-world]", { scale: [1.075, 1] }, { at: timing.pullback, duration: 1.6, ease: motionEase.inOut }],
  ["[data-welcome-brand]", { y: [initialLogoOffset, 0] },
    { at: timing.pullback, duration: motionDuration.ambient, ease: motionEase.smooth }],
  ["[data-welcome-message]", { opacity: [0, 1], y: [motionOffset.md, 0] },
    { at: timing.message, duration: motionDuration.ambient, ease: motionEase.smooth }],
  ["[data-welcome-actions]", { opacity: [0, 1], y: [motionOffset.sm, 0] },
    { at: timing.actions, duration: motionDuration.slower, ease: motionEase.out }],
];

export function useWelcomeTimeline() {
  const [scope, animate] = useAnimate<HTMLElement>();
  const reduced = useAppReducedMotion();
  const [finished, setFinished] = useState(false);

  useEffect(() => {
    if (reduced || finished) return;

    const brand = scope.current?.querySelector<HTMLElement>("[data-welcome-brand]");
    const content = brand?.parentElement;
    if (!brand || !content) return;

    const initialLogoOffset = (content.offsetHeight - brand.offsetHeight) / 2;
    let active = true;
    const animation = animate(welcomeSequence(initialLogoOffset));
    void animation.then(() => {
      if (active) setFinished(true);
    });

    return () => {
      active = false;
      animation.stop();
    };
  }, [animate, finished, reduced, scope]);

  return { scope, reduced, ready: reduced || finished };
}
