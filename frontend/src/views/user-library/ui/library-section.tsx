"use client";

import { ArrowUpRight } from "lucide-react";
import Link from "next/link";
import type { ReactNode } from "react";

import { DiscoveryVideoCardSkeleton } from "@/entities/video";

import { librarySectionTitle, type LibrarySectionId } from "../sections";
import styles from "./user-library.module.scss";

export interface SectionState {
  isPending: boolean;
  isError: boolean;
  isFetching: boolean;
  isFetchNextPageError: boolean;
  hasNextPage: boolean;
  fetchNextPage: (options?: { cancelRefetch?: boolean }) => Promise<unknown>;
  refetch: () => Promise<unknown>;
}

export function LibrarySection({ id, full, count, state, children }: {
  id: LibrarySectionId;
  full: boolean;
  count: number;
  state: SectionState;
  children: ReactNode;
}) {
  const title = librarySectionTitle(id);

  if (!full && count === 0 && !state.isPending && !state.isError) return null;

  return (
    <section aria-label={full ? title : undefined} aria-labelledby={full ? undefined : `library-${id}`}
      className={styles.section}>
      {!full && <div className={styles.sectionHead}>
        <h2 id={`library-${id}`}>{title}</h2>
        {count > 0 && <Link className={styles.control} href={`/for-you/${id}`}
          aria-label={id === "subscriptions" ? "Все подписки" : `Смотреть все — ${title}`}>
          {id === "subscriptions" ? "Все подписки" : "Смотреть все"} <ArrowUpRight aria-hidden="true" />
        </Link>}
      </div>}
      {state.isPending ? (
        <LibrarySkeleton />
      ) : (
        <>
          {count > 0 && <ul className={styles.grid} data-subscriptions={id === "subscriptions" || undefined}>{children}</ul>}
          {state.isError && (count === 0 || state.isFetchNextPageError) ? (
            <div className={styles.feedback} role="status">
              <p>{count ? "Не удалось загрузить продолжение." : "Не удалось загрузить раздел."}</p>
              <button className={styles.control} disabled={state.isFetching} onClick={() => void (
                state.isFetchNextPageError ? state.fetchNextPage({ cancelRefetch: false }) : state.refetch()
              )} type="button">Повторить</button>
            </div>
          ) : count === 0 && <p className={styles.empty}>В этом разделе пока ничего нет.</p>}
          {full && count > 0 && state.hasNextPage && !state.isFetchNextPageError && (
            <button className={styles.control} disabled={state.isFetching}
              onClick={() => void state.fetchNextPage({ cancelRefetch: false })} type="button">
              {state.isFetching ? "Загрузка…" : "Показать ещё"}
            </button>
          )}
        </>
      )}
    </section>
  );
}

export function LibrarySkeleton() {
  return (
    <div aria-label="Загрузка библиотеки" className={styles.grid} role="status">
      {[0, 1, 2].map((item) => <div aria-hidden="true" className={styles.wideItem} key={item}><DiscoveryVideoCardSkeleton /></div>)}
    </div>
  );
}
