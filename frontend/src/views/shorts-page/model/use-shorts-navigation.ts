"use client";

import { useEffect, useRef, type MouseEvent, type PointerEvent, type RefObject } from "react";

const WHEEL_QUIET_MS = 220;
const WHEEL_THRESHOLD = 38;
const SWIPE_THRESHOLD = 48;
const INTERACTIVE = "input, textarea, select, [contenteditable], [role=slider], dialog";

export function useShortsNavigation(
  stage: RefObject<HTMLElement | null>,
  move: (direction: -1 | 1) => void,
  commentsOpen: boolean,
) {
  const moveRef = useRef(move);
  const touch = useRef<{ id: number; x: number; y: number } | null>(null);
  const blockedClick = useRef(false);

  useEffect(() => { moveRef.current = move; }, [move]);

  useEffect(() => {
    const element = stage.current;
    if (!element || commentsOpen) return;

    let applied = false;
    let distance = 0;
    let timer: number | undefined;

    function wheel(event: WheelEvent) {
      if (event.ctrlKey || Math.abs(event.deltaX) > Math.abs(event.deltaY) ||
        (event.target instanceof Element && event.target.closest("dialog"))) return;
      event.preventDefault();
      window.clearTimeout(timer);
      timer = window.setTimeout(() => {
        applied = false;
        distance = 0;
      }, WHEEL_QUIET_MS);

      if (applied) return;
      distance += event.deltaY * (event.deltaMode === WheelEvent.DOM_DELTA_LINE ? WHEEL_THRESHOLD : 1);
      if (event.deltaMode !== WheelEvent.DOM_DELTA_PAGE && Math.abs(distance) < WHEEL_THRESHOLD) return;
      applied = true;
      moveRef.current(event.deltaY > 0 ? 1 : -1);
    }

    function key(event: KeyboardEvent) {
      if (event.defaultPrevented || event.repeat || event.altKey || event.ctrlKey || event.metaKey ||
        (event.target instanceof Element && event.target.closest(`${INTERACTIVE}, [data-shorts-comments]`))) return;
      if (event.key !== "ArrowUp" && event.key !== "ArrowDown") return;
      event.preventDefault();
      moveRef.current(event.key === "ArrowDown" ? 1 : -1);
    }

    element.addEventListener("wheel", wheel, { passive: false });
    document.addEventListener("keydown", key);
    return () => {
      element.removeEventListener("wheel", wheel);
      document.removeEventListener("keydown", key);
      window.clearTimeout(timer);
    };
  }, [commentsOpen, stage]);

  return {
    onPointerDown(event: PointerEvent<HTMLElement>) {
      blockedClick.current = false;
      if (event.isPrimary && event.pointerType === "touch" &&
        (event.target instanceof Element && !event.target.closest("dialog"))) {
        touch.current = { id: event.pointerId, x: event.clientX, y: event.clientY };
      }
    },
    onPointerUp(event: PointerEvent<HTMLElement>) {
      const start = touch.current;
      if (!start || start.id !== event.pointerId) return;
      touch.current = null;

      const delta = event.clientY - start.y;
      if (Math.abs(delta) >= SWIPE_THRESHOLD && Math.abs(delta) > Math.abs(event.clientX - start.x)) {
        blockedClick.current = true;
        move(delta < 0 ? 1 : -1);
      }
    },
    onPointerCancel() { touch.current = null; },
    onClickCapture(event: MouseEvent<HTMLElement>) {
      if (!blockedClick.current || event.detail === 0) return;
      blockedClick.current = false;
      event.stopPropagation();
      event.preventDefault();
    },
  };
}
