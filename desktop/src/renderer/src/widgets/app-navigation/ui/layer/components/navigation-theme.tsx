import { Palette } from "lucide-react";

import { SelectMenu } from "@/shared/ui/select-menu";

import { themeOptions } from "../../../helpers/theme-options";

import { NavigationThemeProps } from "../../../models/types";

import styles from "../../styles/feed-navigation.module.scss";

export const NavigationTheme = ({
  disabled,
  expanded,
  failed,
  theme,
  onThemeChange,
}: NavigationThemeProps) => (
  <div className={styles.theme}>
    <SelectMenu
      compact={!expanded}
      disabled={disabled}
      icon={<Palette aria-hidden="true" />}
      label="Тема оформления"
      onChange={onThemeChange}
      options={themeOptions}
      value={theme}
    />
    {failed && <p role="alert">Тема не сохранена</p>}
  </div>
);
