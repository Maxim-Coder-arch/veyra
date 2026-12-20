"use client";

import { useFeedNavigation } from "../../hooks/use-feed-navigation";

import { NavigationBrand } from "./components/navigation-brand";
import { NavigationLinks } from "./components/navigation-links";
import { NavigationTheme } from "./components/navigation-theme";
import { NavigationToggle } from "./components/navigation-toggle";

import styles from "../styles/feed-navigation.module.scss";

export function FeedNavigation({ compact = false }: { compact?: boolean }) {
  const {
    active,
    expanded,
    destinations,
    toggleButtonRef,
    toggleExpanded,
    openBranches,
    toggleBranch,
    handleEscape,
  } = useFeedNavigation();

  return (
    <aside
      className={styles.navigation}
      data-expanded={!compact && expanded}
      data-watch={compact || undefined}
      onKeyDown={compact ? undefined : handleEscape}
    >
      {!compact && <div className={styles.brandRow}>
        <NavigationBrand />
        <NavigationToggle
          expanded={expanded}
          onToggle={toggleExpanded}
          buttonRef={toggleButtonRef}
        />
      </div>}

      <NavigationLinks
        destinations={destinations}
        active={active}
        openBranches={openBranches}
        onToggleBranch={toggleBranch}
      />

      {!compact && <NavigationTheme expanded={expanded} />}
    </aside>
  );
}