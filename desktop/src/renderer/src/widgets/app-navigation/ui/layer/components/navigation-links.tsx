import { Link } from "@/shared/ui/link";

import type { NavigationLinksProps } from "../../../models/types";

import styles from "../../styles/feed-navigation.module.scss";

export const NavigationLinks = ({
  destinations,
  active,
  expanded,
  onNavigate,
}: NavigationLinksProps) => {
  return (
    <nav
      aria-label="Разделы ленты"
      className={styles.linksRegion}
      id="feed-navigation-links"
    >
      <ul className={styles.links}>
        {destinations.map(({ id, label, icon: Icon, href }) => (
          <li key={id}>
            <Link
              aria-current={active === id ? "location" : undefined}
              aria-label={label}
              className={styles.link}
              href={href}
              onClick={() => onNavigate(id)}
              title={expanded ? undefined : label}
            >
              <Icon aria-hidden="true" />

              <span className={styles.label} aria-hidden="true">
                {label}
              </span>
            </Link>
          </li>
        ))}
      </ul>
    </nav>
  );
};
