import type { RefObject } from "react";

import type { NavigationGroup } from "./destinations.data";

export interface NavigationToggleProps {
  expanded: boolean;
  onToggle: () => void;
  buttonRef: RefObject<HTMLButtonElement | null>;
}

export interface NavigationLinksProps {
  expanded: boolean;
  destinations: NavigationGroup[];
  active: string | undefined;
  openBranches: ReadonlySet<string>;
  onToggleBranch: (id: string) => void;
}
