import { DiscoveryVideoCardSkeleton, ShortCardSkeleton } from "@/entities/video";
import { HOME_VIDEOS_SECTION_ID } from "@/shared/config/navigation";
import { Skeleton } from "@/shared/ui/skeleton";

import { HOME_SHORTS_LIMIT } from "./home-shorts-limit";
import styles from "../styles/main-page.module.scss";

export function VideoGridSkeleton({ count }: { count: number }) {
  return Array.from({ length: count }, (_, index) => (
    <li aria-hidden="true" key={index}><DiscoveryVideoCardSkeleton /></li>
  ));
}

export function MainPageSkeleton({ videosOnly = false }: { videosOnly?: boolean }) {
  return (
    <div aria-busy="true" aria-label="Загрузка ленты" className={styles.feed} role="status">
      {!videosOnly && (
        <div>
          <Skeleton className={styles.headingPlaceholder} />
          <ul className={styles.shorts}>
            {Array.from({ length: HOME_SHORTS_LIMIT }, (_, index) => (
              <li aria-hidden="true" key={index}><ShortCardSkeleton /></li>
            ))}
          </ul>
        </div>
      )}
      <div className={videosOnly ? undefined : styles.videoAnchor} id={videosOnly ? undefined : HOME_VIDEOS_SECTION_ID}>
        {!videosOnly && <Skeleton className={styles.headingPlaceholder} />}
        <ul className={styles.grid}><VideoGridSkeleton count={20} /></ul>
      </div>
    </div>
  );
}
