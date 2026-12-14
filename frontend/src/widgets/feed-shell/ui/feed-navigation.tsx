"use client";

import { AudioLines, Compass, Flame, House, PanelLeft, Palette, UsersRound, Zap } from "lucide-react";
import Link from "next/link";
import { usePathname } from "next/navigation";
import { useEffect, useRef, useState, type KeyboardEvent } from "react";
import { feedThemes, useThemeStore, type FeedTheme } from "@/shared/model/appearance";
import { SelectMenu } from "@/shared/ui/select-menu";
import styles from "./feed-navigation.module.scss";

const destinations = [
  { id: "home", label: "Главная", icon: House },
  { id: "popular", label: "В тренде", icon: Flame },
  { id: "creators", label: "Авторы", icon: UsersRound },
  { id: "shorts", label: "Shorts", icon: Zap },
  { id: "discover", label: "Открытия", icon: Compass },
] as const;

const themeOptions = (Object.keys(feedThemes) as FeedTheme[]).map((theme) => ({ value: theme, label: feedThemes[theme] }));

interface FeedNavigationProps {
  expanded: boolean;
  onExpandedChange: (expanded: boolean) => void;
}

export function FeedNavigation({ expanded, onExpandedChange }: FeedNavigationProps) {
  const pathname = usePathname();
  const theme = useThemeStore((state) => state.theme);
  const setTheme = useThemeStore((state) => state.setTheme);
  const [active, setActive] = useState<string>(destinations[0].id);
  const toggleButton = useRef<HTMLButtonElement>(null);

  useEffect(() => {
    const syncHash = () => {
      const id = window.location.hash.slice(1);
      setActive(pathname === "/" ? destinations.find((item) => item.id === id)?.id ?? "home" : "creators");
    };
    syncHash();
    window.addEventListener("hashchange", syncHash);
    return () => window.removeEventListener("hashchange", syncHash);
  }, [pathname]);

  function closeOnEscape(event: KeyboardEvent<HTMLElement>) {
    if (event.key === "Escape" && !event.defaultPrevented && expanded) {
      onExpandedChange(false);
      toggleButton.current?.focus();
    }
  }

  return (
    <aside className={styles.navigation} data-expanded={expanded} onKeyDown={closeOnEscape}>
      <div className={styles.brandRow}>
        <Link className={styles.brand} href="/" aria-label="Veyra — главная" onClick={() => setActive("home")}>
          <span className={styles.brandMark}><AudioLines aria-hidden="true" /></span>
          <span className={styles.brandText} aria-hidden="true">Veyra</span>
        </Link>
        <button
          aria-label={expanded ? "Свернуть навигацию" : "Раскрыть навигацию"}
          aria-expanded={expanded}
          aria-controls="feed-navigation-links"
          className={styles.toggle}
          onClick={() => onExpandedChange(!expanded)}
          ref={toggleButton}
          type="button"
        >
          <PanelLeft aria-hidden="true" />
        </button>
      </div>
      <nav aria-label="Разделы ленты" className={styles.linksRegion} id="feed-navigation-links">
        <ul className={styles.links}>
          {destinations.map(({ id, label, icon: Icon }) => (
            <li key={id}>
              <Link
                aria-current={active === id ? "location" : undefined}
                aria-label={label}
                className={styles.link}
                href={`/#${id}`}
                onClick={() => setActive(id)}
                title={expanded ? undefined : label}
              >
                <Icon aria-hidden="true" />
                <span className={styles.label} aria-hidden="true">{label}</span>
              </Link>
            </li>
          ))}
        </ul>
      </nav>
      <SelectMenu
        compact={!expanded}
        icon={<Palette aria-hidden="true" />}
        label="Тема оформления"
        onChange={setTheme}
        options={themeOptions}
        value={theme}
      />
    </aside>
  );
}
