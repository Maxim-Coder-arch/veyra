"use client";

import type { KeyboardEventHandler } from "react";

import { useFeedNavigation } from "../../hooks/use-feed-navigation";

import { NavigationLinks } from "./components/navigation-links";
import { NavigationTheme } from "./components/navigation-theme";

import styles from "../styles/feed-navigation.module.scss";

export function FeedNavigation({ compact, expanded, onKeyDown }: {
  compact: boolean;
  expanded: boolean;
  onKeyDown?: KeyboardEventHandler<HTMLElement>;
}) {
  const { active, destinations, openBranches, toggleBranch } = useFeedNavigation();

  return (
    <aside
      className={styles.navigation}
      data-expanded={!compact && expanded}
      data-watch={compact || undefined}
      onKeyDown={onKeyDown}
    >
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