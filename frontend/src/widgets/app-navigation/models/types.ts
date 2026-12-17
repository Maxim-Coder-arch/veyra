import { RefObject } from "react";

import { destinations } from "./destinations.data";

export interface NavigationToggleProps {
  expanded: boolean;
  onToggle: () => void;
  buttonRef: RefObject<HTMLButtonElement | null>;
}

export interface NavigationBrandProps {
  onNavigate: (id: string) => void;
}

export interface NavigationLinksProps {
  destinations: typeof destinations;
  active: string;
  expanded: boolean;
  onNavigate: (id: string) => void;
}
