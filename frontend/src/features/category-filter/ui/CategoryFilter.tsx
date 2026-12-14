import styles from "./CategoryFilter.module.css";

type CategoryFilterProps = {
  categories: readonly string[];
  activeCategory: string;
  onChange: (category: string) => void;
};

export function CategoryFilter({
  categories,
  activeCategory,
  onChange,
}: CategoryFilterProps) {
  return (
    <nav className={styles["filter"]} aria-label="Категории видео">
      {categories.map((category) => {
        const isActive = category === activeCategory;

        return (
          <button
            key={category}
            type="button"
            className={`${styles["item"]} ${isActive ? styles["active"] : ""}`}
            aria-pressed={isActive}
            onClick={() => onChange(category)}
          >
            {category}
          </button>
        );
      })}
    </nav>
  );
}
