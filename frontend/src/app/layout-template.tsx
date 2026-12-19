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
  const isProfilePage = pathname === "/profile";
  const isSettingsPage = pathname === "/settings" || pathname.startsWith("/settings/");
  const hasRail = !isDownloadPage && !isProfilePage && !isSettingsPage;

  if (isAuthPage) {
    return <main>{children}</main>;
  }

  return (
    <FeedShell quiet={isWatchPage}>
      <RouteLoader />

      <a className={styles["skipLink"]} href="#feed">
        К содержимому
      </a>

      <div
        className={styles["frame"]}
        data-has-rail={hasRail}
        data-watch-page={isWatchPage || undefined}
      >
        {hasRail && (
          <div className={styles["rail"]}>
            <div className={styles["railDecor"]} aria-hidden="true" />
            <FeedNavigation compact={isWatchPage} />
          </div>
        )}

        <div className={styles["content"]}>
          <AppHeader
            className={styles["header"]}
            watch={isWatchPage}
            data-home-feed={pathname === "/" || undefined}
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
