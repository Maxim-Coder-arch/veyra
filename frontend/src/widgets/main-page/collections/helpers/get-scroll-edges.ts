import type { ScrollEdges } from "../model/types";

export const getScrollEdges = (element: HTMLElement): ScrollEdges => {
  return {
    start: element.scrollLeft <= 1,
    end: element.scrollLeft + element.clientWidth >= element.scrollWidth - 1,
  };
}