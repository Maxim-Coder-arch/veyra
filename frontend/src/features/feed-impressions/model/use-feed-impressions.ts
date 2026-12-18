"use client";

import { useCallback, useEffect, useRef } from "react";

import { sendFeedClick, sendFeedImpressions } from "@/entities/video";

import { FeedImpressionTracker } from "./impression-tracker";

interface ObservedTarget {
  videoId: string;
  position: number;
}

const VISIBILITY_THRESHOLD = 0.5;

export function useFeedImpressions(feedSessionId: string | null | undefined) {
  const trackerRef = useRef<FeedImpressionTracker | null>(null);
  const observerRef = useRef<IntersectionObserver | null>(null);
  const targetsRef = useRef(new Map<Element, ObservedTarget>());
  const nodesRef = useRef(new Map<string, Element>());
  const callbacksRef = useRef(new Map<string, (node: HTMLElement | null) => void>());

  useEffect(() => {
    if (!feedSessionId) {
      return;
    }

    const tracker = new FeedImpressionTracker(feedSessionId, sendFeedImpressions);
    trackerRef.current = tracker;

    const observer = new IntersectionObserver(
      (entries) => {
        for (const entry of entries) {
          const target = targetsRef.current.get(entry.target);
          if (!target) {
            continue;
          }

          tracker.setVisibility(
            target.videoId,
            target.position,
            entry.isIntersecting ? entry.intersectionRatio : 0,
          );
        }
      },
      { threshold: [0, VISIBILITY_THRESHOLD, 1] },
    );
    observerRef.current = observer;
    for (const node of nodesRef.current.values()) {
      observer.observe(node);
    }

    return () => {
      observer.disconnect();
      observerRef.current = null;
      trackerRef.current = null;
      tracker.dispose();
    };
  }, [feedSessionId]);

  const observe = useCallback((videoId: string, position: number) => {
    const key = `${videoId}:${position}`;
    const existing = callbacksRef.current.get(key);
    if (existing) {
      return existing;
    }

    const callback = (node: HTMLElement | null) => {
      const previous = nodesRef.current.get(key);
      if (previous) {
        observerRef.current?.unobserve(previous);
        targetsRef.current.delete(previous);
        nodesRef.current.delete(key);
      }

      if (node) {
        nodesRef.current.set(key, node);
        targetsRef.current.set(node, { videoId, position });
        observerRef.current?.observe(node);
      }
    };
    callbacksRef.current.set(key, callback);
    return callback;
  }, []);

  const recordClick = useCallback((videoId: string, position: number) => {
    if (!feedSessionId) return;

    void trackerRef.current?.recordClick(
      { videoId, position },
      (clickedId) => sendFeedClick({ feedSessionId, videoId: clickedId }),
    ).catch(() => undefined);
  }, [feedSessionId]);

  return { observe, recordClick };
}
