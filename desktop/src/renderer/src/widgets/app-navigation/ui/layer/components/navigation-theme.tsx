import { Palette } from "lucide-react";

import { SelectMenu } from "@/shared/ui/select-menu";

import { themeOptions } from "../../../helpers/theme-options";

import { NavigationThemeProps } from "../../../models/types";

import styles from "../../styles/feed-navigation.module.scss";

export function NavigationTheme({
  expanded,
  theme,
  onThemeChange,
}: NavigationThemeProps) {
  return (
    <div className={styles.theme}>
      <SelectMenu
        compact={!expanded}
        icon={<Palette aria-hidden="true" />}
        label="Тема оформления"
        onChange={onThemeChange}
        options={themeOptions}
        value={theme}
      />
    </div>
  );
}
