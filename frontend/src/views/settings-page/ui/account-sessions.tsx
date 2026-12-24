"use client";

import { useQuery } from "@tanstack/react-query";
import { Monitor } from "lucide-react";
import { useState } from "react";

import { sessionsOptions } from "@/entities/user-settings";
import type { useAccountActions } from "@/features/user-settings/use-account-actions";
import { Modal } from "@/shared/ui/modal";
import { WorkspaceError, WorkspaceLoading, workspace } from "@/shared/ui/workspace";

import { AccountFeedback, useAccountFeedback } from "./account-form-feedback";
import styles from "./settings.module.scss";

const dateFormat = new Intl.DateTimeFormat("ru-RU", { dateStyle: "medium", timeStyle: "short" });

export function formatAccountDate(date: string | null) {
  if (!date) return "—";
  const parsed = new Date(date);
  return Number.isNaN(parsed.getTime()) ? "—" : dateFormat.format(parsed);
}

export function AccountSessions({ userId, action }: { userId: string; action: ReturnType<typeof useAccountActions>["sessions"] }) {
  const list = useQuery(sessionsOptions(userId));
  const [open, setOpen] = useState(false);
  const feedback = useAccountFeedback();
  const others = list.data?.some(({ isCurrent }) => !isCurrent) ?? false;

  async function revoke() {
    if (action.isPending) return;
    const saved = await feedback.submit(async () => { await action.mutateAsync(); }, "Остальные сессии завершены.");
    if (saved) setOpen(false);
  }

  return (
    <section className={styles.panel}>
      <h3>Активные сессии</h3>
      {list.isPending ? <WorkspaceLoading label="Загрузка сессий" rows={1} /> : list.isError ? (
        <WorkspaceError error={list.error} onRetry={() => void list.refetch()} />
      ) : list.data.length ? (
        <ul className={styles.sessionList}>
          {list.data.map((session) => (
            <li className={styles.session} data-current={session.isCurrent || undefined} key={session.id}>
              <div className={workspace.row}>
                <strong>{session.isCurrent ? "Текущая сессия" : "Другая сессия"}</strong>
                <span>{session.ipAddress || "IP неизвестен"}</span>
              </div>
              <p>{session.userAgent || "Устройство неизвестно"}</p>
              <p className={styles.note}>Вход {formatAccountDate(session.createdAt)} · Действует до {formatAccountDate(session.expiresAt)}</p>
            </li>
          ))}
        </ul>
      ) : <p className={styles.note}>Активных сессий нет.</p>}
      {!open && <AccountFeedback status={feedback.status} />}
      <div className={workspace.actions}>
        <button className={workspace.button} disabled={!others || action.isPending || list.isError} onClick={() => { feedback.setStatus(null); setOpen(true); }} type="button">
          <Monitor aria-hidden="true" /> Завершить остальные сессии
        </button>
      </div>
      <Modal onClose={() => { if (!action.isPending) setOpen(false); }} open={open} title="Завершить остальные сессии?">
        <div className={workspace.sectionHeading}>
          <p>На других устройствах потребуется повторный вход. Если одно из них попытается обновить завершённую сессию, сервер может запросить повторный вход и здесь.</p>
          <AccountFeedback status={feedback.status} />
          <div className={workspace.actions}>
            <button className={workspace.button} disabled={action.isPending} onClick={() => setOpen(false)} type="button">Отмена</button>
            <button className={workspace.danger} disabled={action.isPending} onClick={() => void revoke()} type="button">
              {action.isPending ? "Завершаем…" : "Завершить сессии"}
            </button>
          </div>
        </div>
      </Modal>
    </section>
  );
}
