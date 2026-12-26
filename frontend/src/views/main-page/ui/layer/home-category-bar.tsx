"use client";

import { useQuery } from "@tanstack/react-query";
import { ChevronLeft, ChevronRight } from "lucide-react";
import { useEffect, useRef, useState } from "react";

import { categoriesOptions, type Category } from "@/entities/category";

import styles from "../styles/home-category-bar.module.scss";

type HomeCategoryBarProps = {
  categoryId: string | null;
  onSelect: (categoryId: string | null) => void;
};

function sortCategories(categories: Category[]) {
  return [...categories].sort((a, b) => a.name.localeCompare(b.name, "ru"));
}

export function HomeCategoryBar({ categoryId, onSelect }: HomeCategoryBarProps) {
  const categories = useQuery({ ...categoriesOptions, select: sortCategories });
  const viewport = useRef<HTMLDivElement>(null);
  const list = useRef<HTMLDivElement>(null);
  const [edges, setEdges] = useState({ previous: false, next: false });

  useEffect(() => {
    const scroller = viewport.current;
    const items = list.current;
    if (!scroller || !items) return;

    function updateEdges() {
      if (!scroller) return;
      const { clientWidth, scrollLeft, scrollWidth } = scroller;
      const previous = scrollLeft > 1;
      const next = scrollWidth - clientWidth - scrollLeft > 1;
      setEdges((current) => current.previous === previous && current.next === next
        ? current
        : { previous, next });
    }

    const observer = new ResizeObserver(updateEdges);
    observer.observe(scroller);
    observer.observe(items);
    scroller.addEventListener("scroll", updateEdges, { passive: true });
    updateEdges();

    return () => {
      observer.disconnect();
      scroller.removeEventListener("scroll", updateEdges);
    };
  }, []);

  function scroll(direction: -1 | 1) {
    const scroller = viewport.current;
    if (scroller) scroller.scrollBy({ left: direction * scroller.clientWidth * 0.8 });
  }

  return (
    <div aria-label="Категории главной ленты" className={styles.bar} role="group">
      {edges.previous && (
        <button aria-label="К предыдущим категориям" className={styles.previous} onClick={() => scroll(-1)} type="button">
          <ChevronLeft aria-hidden="true" />
        </button>
      )}
      <div className={styles.viewport} ref={viewport}>
        <div className={styles.list} ref={list}>
          <button aria-pressed={categoryId === null} className={styles.category} onClick={() => onSelect(null)} type="button">
            Все
          </button>
          {categories.data?.map((category) => (
            <button
              aria-pressed={category.id === categoryId}
              className={styles.category}
              key={category.id}
              onClick={() => onSelect(category.id)}
              type="button"
            >
              {category.name}
            </button>
          ))}
          {categories.isError && !categories.data && (
            <button className={styles.category} onClick={() => void categories.refetch()} type="button">
              Повторить загрузку категорий
            </button>
          )}
        </div>
      </div>
      {edges.next && (
        <button aria-label="К следующим категориям" className={styles.next} onClick={() => scroll(1)} type="button">
          <ChevronRight aria-hidden="true" />
        </button>
      )}
    </div>
  );
}
