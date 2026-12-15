"use client";

import { useHorizontalScroll } from "../../hooks/use-horizontal-scroll";

import type { HorizontalSectionProps } from "../../model/types";

import { SectionHeading } from "./components/section-heading";
import { SectionList } from "./components/section-list";

import styles from "../styles/horizontal-section.module.scss";

export const HorizontalSection = ({
  children,
  id,
  title,
  description,
  variant = "video",
}: HorizontalSectionProps) => {
  const {
    listRef,
    edges,
    scrollPrevious,
    scrollNext,
  } = useHorizontalScroll();

  return (
    <section
      aria-labelledby={`${id}-title`}
      className={styles.section}
      id={id}
    >
      <SectionHeading
        id={id}
        title={title}
        description={description}
        edges={edges}
        onScrollPrevious={scrollPrevious}
        onScrollNext={scrollNext}
      />

      <SectionList
        id={id}
        variant={variant}
        listRef={listRef}
      >
        {children}
      </SectionList>
    </section>
  );
}