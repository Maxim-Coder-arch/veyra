import { ChevronRight } from "lucide-react";

import type { NavigationDestination } from "../../../models/destinations.data";
import type { NavigationLinksProps } from "../../../models/types";
import { NavigationLink } from "./navigation-link";
import styles from "../../styles/feed-navigation.module.scss";

function DestinationLink({ item, active }: {
  item: NavigationDestination;
  active: boolean;
}) {
  const Icon = item.icon;
  return (
    <NavigationLink
      aria-current={active ? "location" : undefined}
      aria-label={item.label}
      className={styles.link}
      href={item.href}
      title={item.label}
    >
      <Icon aria-hidden="true" />
      <span className={styles.label} aria-hidden="true">{item.label}</span>
    </NavigationLink>
  );
}

function NavigationChildren({ items, active, open, id }: {
  items: NavigationDestination[];
  active: string | undefined;
  open: boolean;
  id: string;
}) {
  return (
    <div aria-hidden={!open} className={styles.branchMotion} data-open={open} id={id} inert={!open}>
      <div className={styles.branchContent}>
        <ul className={styles.children}>
          {items.map((child) => (
            <li key={child.id}><DestinationLink item={child} active={open && active === child.id} /></li>
          ))}
        </ul>
      </div>
    </div>
  );
}

export function NavigationLinks({ destinations, active, expanded, openBranches, onToggleBranch }: NavigationLinksProps) {
  return (
    <nav aria-label="Разделы ленты" className={styles.linksRegion} id="feed-navigation-links">
      <ul className={styles.links}>
        {destinations.map((item) => {
          const children = item.children?.length ? item.children : undefined;
          const open = expanded && openBranches.has(item.id);
          const parentActive = active === item.id || (!open && Boolean(children?.some((child) => child.id === active)));
          const branchId = `feed-navigation-${item.id}`;

          return (
            <li className={styles.node} key={item.id}>
              {children ? <>
                <div className={styles.parentRow}>
                  <DestinationLink item={item} active={parentActive} />
                  <button
                    aria-controls={branchId}
                    aria-hidden={!expanded}
                    aria-expanded={open}
                    aria-label={`${open ? "Свернуть" : "Раскрыть"} раздел «${item.label}»`}
                    className={styles.branchToggle}
                    inert={!expanded}
                    onClick={() => onToggleBranch(item.id)}
                    type="button"
                  >
                    <ChevronRight aria-hidden="true" />
                  </button>
                </div>
                <NavigationChildren active={active} id={branchId} items={children} open={open} />
              </> : <DestinationLink item={item} active={active === item.id} />}
            </li>
          );
        })}
      </ul>
    </nav>
  );
}
