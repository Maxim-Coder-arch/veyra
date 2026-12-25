import { RefObject } from "react";

import { FeedTheme } from "@/shared/model/appearance";

import { destinations } from "./destinations.data";

export interface NavigationToggleProps {
  expanded: boolean;
  onToggle: () => void;
  buttonRef: RefObject<HTMLButtonElement | null>;
}

export interface NavigationThemeProps {
  disabled: boolean;
  failed: boolean;
  expanded: boolean;
  theme: FeedTheme;
  onThemeChange: (theme: FeedTheme) => void;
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
