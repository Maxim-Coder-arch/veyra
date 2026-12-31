"use client";

import { motion } from "framer-motion";
import { X } from "lucide-react";
import { usePathname } from "next/navigation";
import { useLayoutEffect, useRef, useState, type KeyboardEvent } from "react";

import { motionDuration, motionEase } from "@/shared/config/motion";
import { VIDEO_FEED_PATH, usesLightPalette } from "@/shared/config/navigation";
import { useAppReducedMotion } from "@/shared/model/appearance/use-app-reduced-motion";
import { ReactChildrenLayout } from "@/shared/types/props.type";

import { AppHeader } from "@/widgets/app-header";
import { FeedNavigation, NavigationHeader } from "@/widgets/app-navigation";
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
  const isProfilePage = pathname === "/profile";
  const isSettingsPage = pathname === "/settings" || pathname.startsWith("/settings/");
  const hasRail = !isDownloadPage && !isProfilePage && !isSettingsPage;
  const [sidebarExpanded, setSidebarExpanded] = useState(true);
  const [narrow, setNarrow] = useState(false);
  const [drawerOpen, setDrawerOpen] = useState(false);
  const reducedMotion = useAppReducedMotion();
  const drawer = useRef<HTMLDialogElement>(null);
  const mobile = narrow && hasRail && !compact;
  const expanded = mobile ? drawerOpen : !compact && sidebarExpanded;

  useLayoutEffect(() => {
    setDrawerOpen(false);
  }, [pathname, mobile]);

  const toggleButtonRef = useRef<HTMLButtonElement>(null);
  const frameRef = useRef<HTMLDivElement>(null);
  const headerRef = useRef<HTMLElement>(null);

  useLayoutEffect(() => {
    const frame = frameRef.current;
    const header = headerRef.current;
    if (!frame || !header) return;

    const updateLayout = () => {
      setNarrow(getComputedStyle(frame).getPropertyValue("--layout-drawer").trim() === "1");
      frame.style.setProperty("--layout-header-block-size", `${header.getBoundingClientRect().height}px`);
    };

    updateLayout();
    const observer = new ResizeObserver(updateLayout);
    observer.observe(header, { box: "border-box" });
    return () => observer.disconnect();
  }, [isAuthPage]);

  function handleSidebarEscape(event: KeyboardEvent<HTMLElement>) {
    if (event.key !== "Escape" || event.defaultPrevented || !expanded) return;
    setSidebarExpanded(false);
    toggleButtonRef.current?.focus();
  }

  if (isAuthPage) {
    return <main>{children}</main>;
  }

  return (
    <FeedShell lightPalette={usesLightPalette(pathname)}>
      <RouteLoader />

      <a className={styles["skipLink"]} href="#feed">
        К содержимому
      </a>

      <div
        className={styles.frame}
        data-has-rail={hasRail}
        data-home-page={pathname === "/" || undefined}
        data-nav-expanded={hasRail && expanded || undefined}
        data-wide-feed={pathname === "/" || pathname === VIDEO_FEED_PATH || undefined}
        data-watch-page={compact || undefined}
        data-shorts-page={isShortsPage || undefined}
        ref={frameRef}
      >
        <AppHeader
          className={styles.header}
          watch={compact}
          leading={<NavigationHeader buttonRef={toggleButtonRef}
            expanded={!hasRail || expanded}
            onKeyDown={handleSidebarEscape}
            onToggle={() => {
              if (mobile) {
                drawer.current?.showModal();
                setDrawerOpen(true);
              } else setSidebarExpanded((current) => !current);
            }}
            showToggle={hasRail && !compact} />}
          data-download-page={isDownloadPage || undefined}
          ref={headerRef}
          showSearch={!isDownloadPage}
        />

        {mobile ? (
          <motion.dialog
            className={styles.drawer}
            ref={drawer}
            aria-label="Навигация"
            data-visible={drawerOpen}
            data-reduced={reducedMotion}
            initial="closed"
            animate={drawerOpen ? "open" : "closed"}
            variants={{ closed: { x: "-100%" }, open: { x: "0%" } }}
            transition={{ duration: reducedMotion ? 0 : motionDuration.normal, ease: motionEase.standard }}
            onAnimationComplete={state => {
              if (state === "closed" && !drawerOpen) drawer.current?.close();
            }}
            onCancel={event => {
              event.preventDefault();
              setDrawerOpen(false);
            }}
            onClick={event => {
              if (event.target === event.currentTarget ||
                (event.target instanceof Element && event.target.closest("a"))) setDrawerOpen(false);
            }}>
            <div className={styles.drawerBody}>
              <button type="button" aria-label="Закрыть навигацию" onClick={() => setDrawerOpen(false)}>
                <X aria-hidden="true" />
              </button>
              <FeedNavigation compact={false} expanded />
            </div>
          </motion.dialog>
        ) : hasRail && (
          <div className={styles.rail}>
            <div className={styles.railNavigation}>
              <FeedNavigation compact={compact} expanded={expanded} onKeyDown={handleSidebarEscape} />
            </div>
          </div>
        )}

        <main className={styles.feed} id="feed" tabIndex={-1}>
          {children}
        </main>
      </div>
    </FeedShell>
  );
};
