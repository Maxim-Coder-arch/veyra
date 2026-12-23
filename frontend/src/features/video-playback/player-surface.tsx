"use client";

import { animate, motion, useMotionValue } from "framer-motion";
import { useCallback, useLayoutEffect, useRef, type PointerEvent } from "react";

import { motionDuration, motionEase } from "@/shared/config/motion";
import { useAppReducedMotion } from "@/shared/model/appearance/use-app-reduced-motion";
import { MiniPlayerControls } from "@/shared/ui/video-player";

import { cornerPoint, miniPlayerPoint, nearestCorner, type PlayerCorner } from "./mini-player-position";
import { SessionPlayer, type PlaybackVideo } from "./session-player";
import styles from "./player-host.module.scss";

type PlayerMode = "inline" | "mini" | "hidden";

export function PlayerSurface({ video, slot, mode, onClose, onActivityChange, autoPlay, onEnded }: {
  video: PlaybackVideo;
  slot: HTMLElement | null;
  mode: PlayerMode;
  onClose: () => void;
  autoPlay: boolean;
  onEnded?: () => void;
  onActivityChange: (active: boolean) => void;
}) {
  const surface = useRef<HTMLDivElement>(null);
  const marker = useRef<HTMLDivElement>(null);
  const pageOrigin = useRef<HTMLDivElement>(null);
  const corner = useRef<PlayerCorner>("bottom-right");
  const shownMode = useRef<PlayerMode>("hidden");
  const drag = useRef<{ pointerId: number; offsetX: number; offsetY: number } | null>(null);
  const lastPosition = useRef<{ x: number; y: number; width: number } | null>(null);
  const animations = useRef<{ stop: () => void }[]>([]);
  const x = useMotionValue(0);
  const y = useMotionValue(0);
  const width = useMotionValue(0);
  const reduced = useAppReducedMotion();

  const miniBounds = useCallback(() => {
    const rect = marker.current?.getBoundingClientRect();
    if (!rect) return;
    return {
      width: rect.width,
      limits: {
        left: rect.left,
        top: rect.top,
        right: Math.max(rect.left, document.documentElement.clientWidth - rect.right),
        bottom: Math.max(rect.top, window.innerHeight - rect.bottom),
      },
    };
  }, []);

  const place = useCallback((position: { x: number; y: number; width: number }, smooth: boolean) => {
    const last = lastPosition.current;
    if (last && last.x === position.x && last.y === position.y && last.width === position.width) return;
    lastPosition.current = position;
    for (const animation of animations.current) animation.stop();
    animations.current = [];
    if (!smooth || reduced) {
      x.set(position.x);
      y.set(position.y);
      width.set(position.width);
      return;
    }

    const transition = { duration: motionDuration.fast, ease: motionEase.out };
    animations.current = [
      animate(x, position.x, transition),
      animate(y, position.y, transition),
      animate(width, position.width, transition),
    ];
  }, [reduced, width, x, y]);

  useLayoutEffect(() => {
    let frame = 0;
    function update(smooth = false) {
      if (mode === "mini") {
        const bounds = miniBounds();
        if (!bounds) return;
        const point = drag.current
          ? miniPlayerPoint({ x: x.get(), y: y.get() }, bounds.limits)
          : cornerPoint(corner.current, bounds.limits);
        place({ ...point, width: bounds.width }, smooth);
      } else if (mode === "inline" && slot) {
        if (surface.current?.contains(document.fullscreenElement)) return;
        const origin = pageOrigin.current?.getBoundingClientRect();
        if (!origin) return;
        const rect = slot.getBoundingClientRect();
        place({ x: rect.left - origin.left, y: rect.top - origin.top, width: rect.width }, smooth);
      }
    }

    function enqueue() {
      if (frame) return;
      frame = requestAnimationFrame(() => { frame = 0; update(); });
    }

    const previousMode = shownMode.current;
    const origin = pageOrigin.current?.getBoundingClientRect();
    if (origin && previousMode === "inline" && mode === "mini") {
      x.set(x.get() + origin.left);
      y.set(y.get() + origin.top);
      corner.current = "bottom-right";
    } else if (origin && previousMode === "mini" && mode === "inline") {
      x.set(x.get() - origin.left);
      y.set(y.get() - origin.top);
    }
    update(previousMode !== "hidden" && previousMode !== mode);
    if (mode !== "hidden") shownMode.current = mode;
    const observer = new ResizeObserver(enqueue);
    if (mode === "inline") {
      // The inline surface scrolls with the document. Measure only layout changes.
      for (let element = slot; element; element = element.parentElement) observer.observe(element);
    } else if (mode === "mini" && marker.current) {
      observer.observe(marker.current);
    }
    window.addEventListener("resize", enqueue, { passive: true });
    document.addEventListener("fullscreenchange", enqueue);
    return () => {
      observer.disconnect();
      window.removeEventListener("resize", enqueue);
      document.removeEventListener("fullscreenchange", enqueue);
      cancelAnimationFrame(frame);
      for (const animation of animations.current) animation.stop();
      lastPosition.current = null;
      drag.current = null;
    };
  }, [slot, mode, miniBounds, place, x, y]);

  function handleDragStart(event: PointerEvent<HTMLButtonElement>) {
    if (event.button !== 0 || drag.current) return;
    for (const animation of animations.current) animation.stop();
    drag.current = { pointerId: event.pointerId, offsetX: event.clientX - x.get(), offsetY: event.clientY - y.get() };
    event.currentTarget.setPointerCapture(event.pointerId);
  }

  function handleDrag(event: PointerEvent<HTMLButtonElement>) {
    const current = drag.current;
    const bounds = miniBounds();
    if (!current || current.pointerId !== event.pointerId || !bounds) return;
    const point = miniPlayerPoint({ x: event.clientX - current.offsetX, y: event.clientY - current.offsetY }, bounds.limits);
    lastPosition.current = null;
    x.set(point.x);
    y.set(point.y);
  }

  function moveTo(next: PlayerCorner) {
    const bounds = miniBounds();
    if (!bounds) return;
    corner.current = next;
    place({ ...cornerPoint(next, bounds.limits), width: bounds.width }, true);
  }

  function handleDragEnd(event: PointerEvent<HTMLButtonElement>) {
    if (drag.current?.pointerId !== event.pointerId) return;
    drag.current = null;
    const bounds = miniBounds();
    if (bounds) moveTo(nearestCorner({ x: x.get(), y: y.get() }, bounds.limits));
  }

  return (
    <>
      <div aria-hidden="true" className={styles.pageOrigin} ref={pageOrigin} />
      <div aria-hidden="true" className={styles.miniMeasure} ref={marker} />
      <motion.div aria-hidden={mode === "hidden" || undefined} aria-label={mode === "mini" ? "Мини-плеер" : undefined}
        className={styles.surface} data-mode={mode} inert={mode === "hidden"} ref={surface}
        role={mode === "mini" ? "region" : undefined} style={{ x, y, width }}>
        <SessionPlayer {...video} autoPlay={autoPlay} onEnded={onEnded} mini={mode === "mini"} onActivityChange={onActivityChange}
          miniControls={mode === "mini" ? (
            <MiniPlayerControls href={`/video/${encodeURIComponent(video.id)}`}
              currentCorner={() => corner.current} onCorner={moveTo} onClose={onClose}
              onPointerDown={handleDragStart} onPointerMove={handleDrag}
              onPointerUp={handleDragEnd} onPointerCancel={handleDragEnd} onLostPointerCapture={handleDragEnd} />
          ) : undefined} />
      </motion.div>
    </>
  );
}
