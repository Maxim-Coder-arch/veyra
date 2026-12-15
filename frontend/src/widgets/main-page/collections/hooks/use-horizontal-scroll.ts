import { useCallback, useEffect, useRef, useState } from "react";

import { getScrollEdges } from "../helpers/get-scroll-edges";

import { ScrollEdges } from "../model/types";

export const useHorizontalScroll = () => {
  const listRef = useRef<HTMLUListElement>(null);
  const [edges, setEdges] = useState<ScrollEdges>({
    start: true,
    end: true,
  });

  const updateEdges = useCallback(() => {
    const list = listRef.current;

    if (!list) return;

    const nextEdges = getScrollEdges(list);

    setEdges((current) =>
      current.start === nextEdges.start && current.end === nextEdges.end
        ? current
        : nextEdges,
    );
  }, []);

  useEffect(() => {
    const list = listRef.current;

    if (!list) return;

    const resizeObserver = new ResizeObserver(updateEdges);

    resizeObserver.observe(list);

    for (const item of list.children) {
      resizeObserver.observe(item);
    }

    list.addEventListener("scroll", updateEdges, { passive: true });

    updateEdges();

    return () => {
      resizeObserver.disconnect();
      list.removeEventListener("scroll", updateEdges);
    };
    
  }, [updateEdges]);

  const scroll = useCallback(
    (direction: -1 | 1) => {
      const list = listRef.current;

      if (!list) {
        return;
      }

      if (direction === -1 && edges.start) {
        return;
      }

      if (direction === 1 && edges.end) {
        return;
      }

      list.scrollBy({
        left: direction * list.clientWidth,
        behavior: "smooth",
      });
    },
    [edges],
  );

  const scrollPrevious = useCallback(() => {

    scroll(-1);

  }, [scroll]);

  const scrollNext = useCallback(() => {

    scroll(1);

  }, [scroll]);

  return {
    listRef,
    edges,
    scrollPrevious,
    scrollNext,
  };
}