import type { Metadata } from "next";
import type { ReactNode } from "react";

import { AppHeader } from "@/widgets/app-header";
import { FeedNavigation } from "@/widgets/app-navigation";
import { FeedShell } from "@/widgets/main-page/feed-shell";

import "./styles/css/globals.css";
import styles from "./styles/scss/layout.module.scss";

export const metadata: Metadata = {
  title: {
    default: "veyra — видеоплатформа",
    template: "%s — veyra",
  },
  description:
    "Видеоплатформа veyra: лента, карточки видео, поиск и просмотр.",
};

export default function RootLayout({ children }: Readonly<{ children: ReactNode }>) {
  return (
    <html lang="ru">
      <body>
        <FeedShell>
          <a className={styles.skipLink} href="#feed">К содержимому</a>
          <div className={styles.frame}>
            <div className={styles.rail}>
              <div className={styles.railDecor} aria-hidden="true" />
              <FeedNavigation />
            </div>
            <AppHeader className={styles.header} />
            <main className={styles.feed} id="feed" tabIndex={-1}>
              {children}
            </main>
          </div>
        </FeedShell>
      </body>
    </html>
  );
}
