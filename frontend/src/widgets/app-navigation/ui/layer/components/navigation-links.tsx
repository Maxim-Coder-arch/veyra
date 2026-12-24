import { AnimatePresence, motion, useIsPresent } from "framer-motion";
import { ChevronRight } from "lucide-react";

import { motionDuration, motionEase } from "@/shared/config/motion";
import { useAppReducedMotion } from "@/shared/model/appearance";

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

function NavigationChildren({ items, active, reduced }: {
  items: NavigationDestination[];
  active: string | undefined;
  reduced: boolean;
}) {
  const present = useIsPresent();

  return (
    <motion.div
      className={styles.branchMotion}
      initial={reduced ? false : { height: 0, opacity: 0 }}
      animate={{ height: "auto", opacity: 1 }}
      exit={{ height: 0, opacity: 0 }}
      transition={{ duration: reduced ? 0 : motionDuration.fast, ease: motionEase.out }}
      inert={!present}
    >
      <ul className={styles.children}>
        {items.map((child) => (
          <li key={child.id}><DestinationLink item={child} active={active === child.id} /></li>
        ))}
      </ul>
    </motion.div>
  );
}

export function NavigationLinks({ destinations, active, openBranches, onToggleBranch }: NavigationLinksProps) {
  const reduced = useAppReducedMotion();

  return (
    <nav aria-label="Разделы ленты" className={styles.linksRegion} id="feed-navigation-links">
      <ul className={styles.links}>
        {destinations.map((item) => {
          const children = item.children?.length ? item.children : undefined;
          const open = openBranches.has(item.id);
          const branchId = `feed-navigation-${item.id}`;

          return (
            <li className={styles.node} key={item.id}>
              {children ? <>
                <div className={styles.parentRow}>
                  <DestinationLink item={item} active={active === item.id} />
                  <button
                    aria-controls={branchId}
                    aria-expanded={open}
                    aria-label={`${open ? "Свернуть" : "Раскрыть"} раздел «${item.label}»`}
                    className={styles.branchToggle}
                    onClick={() => onToggleBranch(item.id)}
                    type="button"
                  >
                    <ChevronRight aria-hidden="true" />
                  </button>
                </div>
                <div id={branchId}>
                  <AnimatePresence initial={false}>
                    {open && <NavigationChildren items={children} active={active} reduced={reduced} />}
                  </AnimatePresence>
                </div>
              </> : <DestinationLink item={item} active={active === item.id} />}
            </li>
          );
        })}
      </ul>
    </nav>
  );
}
