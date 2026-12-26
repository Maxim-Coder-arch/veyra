"use client";

import { usePathname, useSearchParams } from "next/navigation";
import { Suspense, type KeyboardEventHandler } from "react";

import { isTrendingPath, readTrendingPeriod } from "@/shared/config/navigation/trending";

import { useFeedNavigation } from "../../hooks/use-feed-navigation";
import { trendingDestination } from "../../models/destinations.data";
import type { NavigationLinksProps } from "../../models/types";

import { NavigationLinks } from "./components/navigation-links";
import { NavigationTheme } from "./components/navigation-theme";

import styles from "../styles/feed-navigation.module.scss";

function TrendingNavigationLinks(props: NavigationLinksProps) {
  const period = readTrendingPeriod(useSearchParams().get("period"));
  const destinations = props.destinations.map((item) => item.id === "trending" ? trendingDestination(period) : item);

  return <NavigationLinks {...props} destinations={destinations} />;
}

export function FeedNavigation({ compact, expanded, onKeyDown }: {
  compact: boolean;
  expanded: boolean;
  onKeyDown?: KeyboardEventHandler<HTMLElement>;
}) {
  const { active, destinations, openBranches, toggleBranch } = useFeedNavigation();
  const inTrending = isTrendingPath(usePathname());
  const showTree = !compact && expanded;
  const links = { destinations, active, expanded: showTree, openBranches, onToggleBranch: toggleBranch };

  return (
    <aside
      className={styles.navigation}
      data-expanded={showTree}
      data-watch={compact || undefined}
      onKeyDown={onKeyDown}
    >
      {inTrending ? (
        <Suspense fallback={<NavigationLinks {...links} />}>
          <TrendingNavigationLinks {...links} />
        </Suspense>
      ) : <NavigationLinks {...links} />}

      {!compact && <NavigationTheme expanded={expanded} />}
    </aside>
  );
}