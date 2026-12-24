import { PanelLeft } from "lucide-react";

import type { NavigationToggleProps } from "../../../models/types";

import styles from "../../styles/feed-navigation.module.scss";

export const NavigationToggle = ({
  expanded,
  onToggle,
  buttonRef,
}: NavigationToggleProps) => (
  <button
    aria-label={expanded ? "Свернуть навигацию" : "Раскрыть навигацию"}
    aria-expanded={expanded}
    aria-controls="feed-navigation-links"
    className={styles.toggle}
    onClick={onToggle}
    ref={buttonRef}
    type="button"
  >
    <PanelLeft aria-hidden="true" />
  </button>
);
