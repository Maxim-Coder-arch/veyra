"use client";

import { useCallback } from "react";

interface FeedMoreProps {
  className?: string;
  query: {
    data?: { pages: readonly unknown[] };
    isFetching: boolean;
    fetchNextPage: (options: { cancelRefetch: boolean }) => Promise<unknown>;
  };
  label?: string;
}

// The same button is the observer target and the keyboard / no-observer fallback.
// A ref cleanup invalidates queued callbacks on filter changes and unmount.
export function FeedMore({ className, query, label = "Показать ещё" }: FeedMoreProps) {
  const { isFetching: busy, fetchNextPage } = query;
  // A fast response may batch both fetching transitions into one render.
  const pageCount = query.data?.pages.length;
  const load = useCallback(() => {
    if (!busy) void fetchNextPage({ cancelRefetch: false });
  }, [busy, fetchNextPage]);

  const observe = useCallback((button: HTMLButtonElement | null) => {
    if (!button || !pageCount || busy || typeof IntersectionObserver === "undefined") return;
    let active = true;
    const observer = new IntersectionObserver(entries => {
      if (!active || !entries.some(entry => entry.isIntersecting)) return;
      active = false;
      observer.disconnect();
      load();
    }, { rootMargin: "400px 0px" });
    observer.observe(button);
    return () => {
      active = false;
      observer.disconnect();
    };
  }, [busy, load, pageCount]);

  return (
    <button className={className} type="button" ref={observe} onClick={load}
      disabled={busy} aria-live="polite">
      {busy ? "Загрузка…" : label}
    </button>
  );
}
