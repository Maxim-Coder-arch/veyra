"use client";

import { useFeedNavigation } from "../../hooks/use-feed-navigation";

import { NavigationBrand } from "./components/navigation-brand";
import { NavigationLinks } from "./components/navigation-links";
import { NavigationTheme } from "./components/navigation-theme";
import { NavigationToggle } from "./components/navigation-toggle";

import styles from "../styles/feed-navigation.module.scss";

export function FeedNavigation() {
  const {
    active,
    expanded,
    theme,
    destinations,
    toggleButtonRef,
    setTheme,
    toggleExpanded,
    handleNavigation,
    handleEscape,
  } = useFeedNavigation();

  return (
    <aside
      className={styles.navigation}
      data-expanded={expanded}
      onKeyDown={handleEscape}
    >
      <div className={styles.brandRow}>
        <NavigationBrand onNavigate={handleNavigation} />
        <NavigationToggle
          expanded={expanded}
          onToggle={toggleExpanded}
          buttonRef={toggleButtonRef}
        />
      </div>

      <NavigationLinks
        destinations={destinations}
        active={active}
        expanded={expanded}
        onNavigate={handleNavigation}
      />

      <NavigationTheme
        expanded={expanded}
        theme={theme}
        onThemeChange={setTheme}
      />
    </aside>
  );
}