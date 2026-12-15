"use client";

import { ArrowUpDown, Clapperboard } from "lucide-react";

import { SelectMenu } from "@/shared/ui/select-menu";

import type {
  TrendingFormat,
  TrendingSort,
  TrendingToolbarProps,
} from "../../model/types";

import styles from "../styles/trending-toolbar.module.scss";

const formatOptions: readonly { value: TrendingFormat; label: string }[] = [
  { value: "all", label: "Все форматы" },
  { value: "video", label: "Видео" },
  { value: "short", label: "Shorts" },
];

const sortOptions: readonly { value: TrendingSort; label: string }[] = [
  { value: "views", label: "По просмотрам" },
  { value: "title", label: "По названию" },
  { value: "author", label: "По автору" },
];

export function TrendingToolbar({
  topics,
  topic,
  format,
  sort,
  onTopicChange,
  onFormatChange,
  onSortChange,
}: TrendingToolbarProps) {
  return (
    <section aria-label="Настройки подборки" className={styles.toolbar}>
      <div aria-label="Темы" className={styles.topics} role="group">
        {topics.map((item) => (
          <button
            aria-pressed={topic === item.id}
            className={styles.topic}
            key={item.id}
            onClick={() => onTopicChange(item.id)}
            type="button"
          >
            {item.label}
          </button>
        ))}
      </div>

      <div className={styles.controls}>
        <SelectMenu
          icon={<Clapperboard aria-hidden="true" />}
          label="Формат"
          onChange={onFormatChange}
          options={formatOptions}
          value={format}
        />

        <SelectMenu
          icon={<ArrowUpDown aria-hidden="true" />}
          label="Сортировка"
          onChange={onSortChange}
          options={sortOptions}
          value={sort}
        />
      </div>
    </section>
  );
}
