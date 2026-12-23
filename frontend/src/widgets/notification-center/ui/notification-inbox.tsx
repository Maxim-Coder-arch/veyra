"use client";

import { useInfiniteQuery } from "@tanstack/react-query";
import { motion, useIsPresent } from "framer-motion";
import { Bell, CheckCheck, RefreshCw, X } from "lucide-react";
import { useEffect, useRef } from "react";

import { notificationsOptions } from "@/entities/notification";
import { motionDuration, motionEase, motionOffset } from "@/shared/config/motion";
import { useAppReducedMotion } from "@/shared/model/appearance/use-app-reduced-motion";
import { Skeleton } from "@/shared/ui/skeleton";

import { useNotificationActions, type NotificationAction } from "../model/use-notification-actions";
import { NotificationRow } from "./notification-row";
import styles from "./notification-center.module.scss";

interface NotificationInboxProps {
  viewerId: string;
  unreadCount: number | undefined;
  id: string;
  onClose: () => void;
  onNavigate: (href: string) => void;
}

export function NotificationInbox({ viewerId, unreadCount, id, onClose, onNavigate }: NotificationInboxProps) {
  const inbox = useInfiniteQuery(notificationsOptions(viewerId));
  const actions = useNotificationActions(viewerId);
  const submitting = useRef(false);
  const heading = useRef<HTMLHeadingElement>(null);
  const previousUnread = useRef(unreadCount);
  const isPresent = useIsPresent();
  const reducedMotion = useAppReducedMotion();
  const rows = inbox.data?.pages.flatMap((page) => page.items) ?? [];
  const hasUnread = Boolean(unreadCount || rows.some((item) => !item.readAt));

  useEffect(() => { heading.current?.focus({ preventScroll: true }); }, []);

  useEffect(() => {
    const changed = previousUnread.current !== undefined && unreadCount !== previousUnread.current;
    previousUnread.current = unreadCount;
    if (changed && (inbox.data?.pages.length ?? 0) > 1 && !inbox.isFetching && !actions.isPending) {
      void inbox.refetch({ cancelRefetch: false });
    }
  }, [actions.isPending, inbox.data?.pages.length, inbox.isFetching, inbox.refetch, unreadCount]);

  async function run(action: NotificationAction) {
    if (submitting.current || !isPresent) return;
    submitting.current = true;
    const previouslyFocused = document.activeElement;
    try {
      const href = await actions.mutateAsync(action);
      if (href) onNavigate(href);
    } catch {
      // The mutation error is rendered in the inbox.
    } finally {
      if (previouslyFocused && !previouslyFocused.isConnected && document.activeElement === document.body) {
        heading.current?.focus({ preventScroll: true });
      }
      submitting.current = false;
    }
  }

  return (
    <motion.section
      aria-label="Уведомления"
      className={styles.panel}
      id={id}
      inert={!isPresent}
      role="dialog"
      initial={{ opacity: 0, y: reducedMotion ? 0 : -motionOffset.xs }}
      animate={{ opacity: 1, y: 0 }}
      exit={{ opacity: 0, y: reducedMotion ? 0 : -motionOffset.xs }}
      transition={{ duration: reducedMotion ? 0 : motionDuration.fast, ease: motionEase.out }}
    >
      <div className={styles.header}>
        <h2 className={styles.title} ref={heading} tabIndex={-1}>Уведомления</h2>
        <div className={styles.toolbar}>
          <button aria-disabled={!hasUnread || actions.isPending} aria-label="Отметить все прочитанными"
            className={styles.iconButton} onClick={() => { if (hasUnread) void run({ kind: "read-all" }); }}
            title="Отметить все прочитанными" type="button">
            <CheckCheck aria-hidden="true" />
          </button>
          <button aria-label="Закрыть уведомления" className={styles.iconButton} onClick={onClose} type="button">
            <X aria-hidden="true" />
          </button>
        </div>
      </div>

      {actions.isPending && <span className={styles.srOnly} role="status">Выполняем действие…</span>}
      {actions.isError && <p className={styles.error} role="alert">
        {actions.variables?.kind === "open" ? "Не удалось открыть уведомление." : "Не удалось выполнить действие."}
        {" "}Попробуйте ещё раз.
      </p>}

      <div className={styles.body}>
        {inbox.isPending ? (
          <div className={styles.loading} aria-label="Загружаем уведомления" role="status">
            {[0, 1, 2].map((row) => <Skeleton className={styles.placeholder} key={row} />)}
          </div>
        ) : inbox.isError && !inbox.data ? (
          <div className={styles.state}>
            <p role="alert">Не удалось загрузить уведомления.</p>
            <button className={styles.textButton} onClick={() => void inbox.refetch()} type="button">
              <RefreshCw aria-hidden="true" /> Повторить
            </button>
          </div>
        ) : (
          <>
            {rows.length ? (
              <ul aria-label="Список уведомлений" className={styles.list}>
                {rows.map((item) => <NotificationRow busy={actions.isPending} item={item}
                  key={item.id} run={(action) => void run(action)} viewerId={viewerId} />)}
              </ul>
            ) : (
              <div className={styles.state} role="status">
                <Bell aria-hidden="true" />
                <p>Пока нет уведомлений</p>
              </div>
            )}
            {inbox.isRefetchError && !inbox.isFetchNextPageError && (
              <div className={styles.footer}>
                <p role="alert">Не удалось обновить уведомления.</p>
                <button className={styles.textButton} disabled={inbox.isFetching}
                  onClick={() => void inbox.refetch()} type="button">Обновить</button>
              </div>
            )}
            {inbox.hasNextPage && (
              <div className={styles.footer}>
                {inbox.isFetchNextPageError && <p role="alert">Не удалось загрузить следующие уведомления.</p>}
                <button className={styles.textButton} disabled={inbox.isFetching}
                  onClick={() => void inbox.fetchNextPage({ cancelRefetch: false })} type="button">
                  {inbox.isFetchingNextPage ? "Загружаем…" : inbox.isFetchNextPageError ? "Повторить" : "Показать ещё"}
                </button>
              </div>
            )}
          </>
        )}
      </div>
    </motion.section>
  );
}
