import type { KeyboardEventHandler, RefObject } from "react";

import { NavigationBrand } from "./components/navigation-brand";
import { NavigationToggle } from "./components/navigation-toggle";
import styles from "../styles/feed-navigation.module.scss";

export function NavigationHeader({ expanded, showToggle, onToggle, onKeyDown, buttonRef }: {
  expanded: boolean;
  showToggle: boolean;
  onToggle: () => void;
  onKeyDown?: KeyboardEventHandler<HTMLDivElement>;
  buttonRef: RefObject<HTMLButtonElement | null>;
}) {
  return (
    <div className={styles.brandRow} data-expanded={expanded} onKeyDown={onKeyDown}>
      {showToggle && <NavigationToggle expanded={expanded} onToggle={onToggle} buttonRef={buttonRef} />}
      <NavigationBrand />
    </div>
  );
}
