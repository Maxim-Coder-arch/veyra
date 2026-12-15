import { ReactChildrenLayout } from "@/shared/types/props.type";

import { AppHeader } from "@/widgets/app-header";
import { FeedNavigation } from "@/widgets/app-navigation";

import { FeedShell } from "@/widgets/main-page/feed-shell";

import styles from "./styles/scss/layout.module.scss";
import { RouteLoader } from "@/widgets/route-loader";

export const LayoutTemplate = ({ children }: Readonly<ReactChildrenLayout>) => {
    return (
      <html lang="ru">
        <body>
          <FeedShell>
            <RouteLoader />
            <a className={styles.skipLink} href="#feed">К содержимому</a>
            <div className={styles.frame}>
              <div className={styles.rail}>
                <div className={styles.railDecor} aria-hidden="true" />
                <FeedNavigation />
              </div>
              <div className={styles.content}>
                <AppHeader className={styles.header} />
                <main className={styles.feed} id="feed" tabIndex={-1}>
                  {children}
                </main>
              </div>
            </div>
          </FeedShell>
        </body>
      </html>
    )
}