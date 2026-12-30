import { useEffect, useRef } from "react";

export function useLoadMore(enabled: boolean, fetchNextPage: (options: { cancelRefetch: boolean }) => void) {
  const ref = useRef<HTMLDivElement>(null);
  useEffect(() => {
    if (!enabled || !ref.current || typeof IntersectionObserver === "undefined") return;
    const observer = new IntersectionObserver(([entry]) => {
      if (entry.isIntersecting) fetchNextPage({ cancelRefetch: false });
    }, { rootMargin: "400px 0px" });
    observer.observe(ref.current);
    return () => observer.disconnect();
  }, [enabled, fetchNextPage]);
  return ref;
}
