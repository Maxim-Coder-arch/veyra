
import { useEffect } from "react";
import { useLocation } from "react-router-dom";

import { ReactChildrenLayout } from "@/shared/types/props.type";

import { AppHeader } from "@/widgets/app-header";
import { FeedNavigation } from "@/widgets/app-navigation";
import { FeedShell } from "@/widgets/main-page/feed-shell";
import { RouteLoader } from "@/widgets/route-loader";

import styles from "./styles/scss/layout.module.scss";

export const LayoutTemplate = ({
  children,
}: Readonly<ReactChildrenLayout>) => {
  const { pathname, hash } = useLocation();
  const isAuthPage = pathname.startsWith("/auth/");
  const isDownloadPage = pathname === "/download";
  const isProfilePage = pathname === "/profile";
  const isSettingsPage = pathname === "/settings" || pathname.startsWith("/settings/");
  const hasRail = !isDownloadPage && !isProfilePage && !isSettingsPage;

  useEffect(() => {
    if (!hash) return;

    const id = hash.replace(/^#/, "");
    const target = document.getElementById(id);

    if (target) {
      target.scrollIntoView({ behavior: "smooth", block: "start" });
    }
  }, [pathname, hash]);

  if (isAuthPage) {
    return <main>{children}</main>;
  }

  return (
    <FeedShell>
      <RouteLoader />

      <a className={styles["skipLink"]} href="#feed">
        К содержимому
      </a>

      <div className={styles["frame"]} data-has-rail={hasRail}>
        {hasRail && (
          <div className={styles["rail"]}>
            <div className={styles["railDecor"]} aria-hidden="true" />
            <FeedNavigation />
          </div>
        )}

        <div className={styles["content"]}>
          <AppHeader
            className={styles["header"]}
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
