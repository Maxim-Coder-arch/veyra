"use client";

import { usePathname } from "next/navigation";

import { ReactChildrenLayout } from "@/shared/types/props.type";

import { AppHeader } from "@/widgets/app-header";
import { FeedNavigation } from "@/widgets/app-navigation";
import { FeedShell } from "@/widgets/main-page/feed-shell";
import { RouteLoader } from "@/widgets/route-loader";

import styles from "./styles/scss/layout.module.scss";

export const LayoutTemplate = ({
  children,
}: Readonly<ReactChildrenLayout>) => {
  const pathname = usePathname();
  const isAuthPage = pathname.startsWith("/auth/");
  const isDownloadPage = pathname === "/download";
  const isWatchPage = pathname.startsWith("/video/");
  const isShortsPage = pathname === "/shorts" || pathname.startsWith("/shorts/");
  const compact = isWatchPage || isShortsPage;
  const isLibraryPage = pathname === "/for-you" || pathname.startsWith("/for-you/");
  const isProfilePage = pathname === "/profile";
  const isSettingsPage = pathname === "/settings" || pathname.startsWith("/settings/");
  const hasRail = !isDownloadPage && !isProfilePage && !isSettingsPage;

  if (isAuthPage) {
    return <main>{children}</main>;
  }

  return (
    <FeedShell quiet={compact}>
      <RouteLoader />

      <a className={styles["skipLink"]} href="#feed">
        К содержимому
      </a>

      <div
        className={styles["frame"]}
        data-has-rail={hasRail}
        data-watch-page={compact || undefined}
        data-shorts-page={isShortsPage || undefined}
      >
        {hasRail && (
          <div className={styles["rail"]}>
            <div className={styles["railDecor"]} aria-hidden="true" />
            <FeedNavigation compact={compact || isLibraryPage} />
          </div>
        )}

        <div className={styles["content"]}>
          <AppHeader
            className={styles["header"]}
            watch={compact}
            data-home-feed={pathname === "/" || isLibraryPage || undefined}
            data-compact-on-mobile={isProfilePage || isSettingsPage || undefined}
            data-download-page={isDownloadPage || undefined}
            showSearch={!isDownloadPage}
          />

          <main className={styles["feed"]} id="feed" tabIndex={-1}>
            {children}
          </main>
        </div>
      </div>
    </FeedShell>
  );
};
