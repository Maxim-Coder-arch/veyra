import { SectionListProps } from "../../../model/types";

import styles from "../../styles/horizontal-section.module.scss";

export const SectionList = ({
  children,
  id,
  variant,
  listRef,
}: SectionListProps) => {
  return (
    <ul
      className={styles.row}
      data-variant={variant}
      id={`${id}-row`}
      ref={listRef}
    >
      {children}
    </ul>
  );
}