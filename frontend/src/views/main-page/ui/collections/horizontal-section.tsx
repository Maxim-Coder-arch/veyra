"use client";

import { ArrowLeft, ArrowRight } from "lucide-react";
import { useEffect, useRef, useState, type PropsWithChildren } from "react";
import styles from "./horizontal-section.module.scss";

interface HorizontalSectionProps extends PropsWithChildren {
  id: string;
  title: string;
  description?: string;
  variant?: "video" | "short" | "creator";
}

export function HorizontalSection({ children, id, title, description, variant = "video" }: HorizontalSectionProps) {
  const row = useRef<HTMLUListElement>(null);
  const [edges, setEdges] = useState({ start: true, end: true });

  useEffect(() => {
    const list = row.current;
    if (!list) return;

    function updateEdges() {
      if (!list) return;
      const start = list.scrollLeft <= 1;
      const end = list.scrollLeft + list.clientWidth >= list.scrollWidth - 1;
      setEdges((current) => current.start === start && current.end === end ? current : { start, end });
    }

    const observer = new ResizeObserver(updateEdges);
    observer.observe(list);
    for (const item of list.children) observer.observe(item);
    list.addEventListener("scroll", updateEdges, { passive: true });
    updateEdges();
    return () => {
      observer.disconnect();
      list.removeEventListener("scroll", updateEdges);
    };
  }, [children]);

  function scroll(direction: number) {
    if (direction < 0 ? edges.start : edges.end) return;
    const list = row.current;
    if (list) list.scrollBy({ left: direction * list.clientWidth });
  }

  return (
    <section aria-labelledby={`${id}-title`} className={styles.section} id={id}>
      <div className={styles.heading}>
        <div>
          <h2 id={`${id}-title`}>{title}</h2>
          {description && <p>{description}</p>}
        </div>
        <div className={styles.controls} aria-label={`Прокрутка: ${title}`} role="group" hidden={edges.start && edges.end}>
          <button aria-controls={`${id}-row`} aria-disabled={edges.start} aria-label={`${title}: назад`} onClick={() => scroll(-1)} type="button">
            <ArrowLeft aria-hidden="true" />
          </button>
          <button aria-controls={`${id}-row`} aria-disabled={edges.end} aria-label={`${title}: вперёд`} onClick={() => scroll(1)} type="button">
            <ArrowRight aria-hidden="true" />
          </button>
        </div>
      </div>
      <ul className={styles.row} data-variant={variant} id={`${id}-row`} ref={row}>
        {children}
      </ul>
    </section>
  );
}
