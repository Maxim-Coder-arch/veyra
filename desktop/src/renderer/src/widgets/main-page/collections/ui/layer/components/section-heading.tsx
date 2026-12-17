import { SectionHeadingProps } from "../../../model/types";

import { SectionScrollControls } from "./section-scroll-controls";

import styles from "../../styles/horizontal-section.module.scss";

export const SectionHeading = ({
  id,
  title,
  description,
  edges,
  onScrollPrevious,
  onScrollNext,
}: SectionHeadingProps) => {
  return (
    <div className={styles.heading}>
      <div>
        <h2 id={`${id}-title`}>{title}</h2>

        {description && <p>{description}</p>}
      </div>

      <SectionScrollControls
        id={id}
        title={title}
        edges={edges}
        onScrollPrevious={onScrollPrevious}
        onScrollNext={onScrollNext}
      />
    </div>
  );
}