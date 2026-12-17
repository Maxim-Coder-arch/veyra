import { Palette } from "lucide-react";

import { preferencesResource } from "@/entities/user-settings";
import { useSaveSettings } from "@/features/user-settings/use-save-settings";
import { useThemeStore, type FeedTheme } from "@/shared/model/appearance";
import { useCurrentUser } from "@/shared/model/auth";
import { SelectMenu } from "@/shared/ui/select-menu";

import { themeOptions } from "../../../helpers/theme-options";
import styles from "../../styles/feed-navigation.module.scss";

export function NavigationTheme({ expanded }: { expanded: boolean }) {
  const { data: user } = useCurrentUser();
  const theme = useThemeStore((state) => state.theme);
  const setTheme = useThemeStore((state) => state.setTheme);
  const save = useSaveSettings(preferencesResource, user?.id ?? "");

  function choose(value: FeedTheme) {
    if (user) save.mutate({ theme: value });
    else setTheme(value);
  }

  return (
    <div className={styles.theme}>
      <SelectMenu
        compact={!expanded}
        disabled={save.isPending}
        icon={<Palette aria-hidden="true" />}
        label="Тема оформления"
        onChange={choose}
        options={themeOptions}
        value={theme}
      />
      {save.isError && <p className={styles.themeError} role="alert">Тема не сохранена</p>}
    </div>
  );
}
