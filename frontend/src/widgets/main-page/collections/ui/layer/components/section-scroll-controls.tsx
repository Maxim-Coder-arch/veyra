import { ArrowLeft, ArrowRight } from "lucide-react";

import { SectionScrollControlsProps } from "../../../model/types";

import styles from "../../styles/horizontal-section.module.scss";

export const SectionScrollControls = ({
  id,
  title,
  edges,
  onScrollPrevious,
  onScrollNext,
}: SectionScrollControlsProps) => {
  return (
    <div
      aria-label={`Прокрутка: ${title}`}
      className={styles.controls}
      role="group"
      hidden={edges.start && edges.end}
    >
      <button
        aria-controls={`${id}-row`}
        aria-disabled={edges.start}
        aria-label={`${title}: назад`}
        onClick={onScrollPrevious}
        type="button"
      >
        <ArrowLeft aria-hidden="true" />
      </button>

      <button
        aria-controls={`${id}-row`}
        aria-disabled={edges.end}
        aria-label={`${title}: вперёд`}
        onClick={onScrollNext}
        type="button"
      >
        <ArrowRight aria-hidden="true" />
      </button>
    </div>
  );
}