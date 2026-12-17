"use client";

import { useQuery } from "@tanstack/react-query";

import { accountOptions } from "@/entities/user-settings";
import { useAccountActions } from "@/features/user-settings/use-account-actions";
import { useCurrentUser } from "@/shared/model/auth";
import { WorkspaceError, WorkspaceLoading, workspace } from "@/shared/ui/workspace";

import { AccountEmail } from "./account-email";
import { AccountPassword } from "./account-password";
import { AccountSessions, formatAccountDate } from "./account-sessions";
import { DeleteAccount } from "./delete-account";
import styles from "./settings.module.scss";

export function AccountSection() {
  const userId = useCurrentUser().data?.id ?? "";
  const query = useQuery(accountOptions(userId));
  const actions = useAccountActions(userId);
  if (query.isPending) return <WorkspaceLoading label="Загрузка аккаунта" />;
  if (query.isError && !query.data) return <WorkspaceError error={query.error} onRetry={() => void query.refetch()} />;

  const account = query.data;
  return (
    <div className={workspace.stack}>
      {account && (
        <>
          <section aria-label="Информация об аккаунте" className={styles.panel}>
            <h3>Информация об аккаунте</h3>
            <dl className={styles.accountFacts}>
              <div><dt>Почта</dt><dd>{account.email || "—"}</dd></div>
              <div><dt>Подтверждение почты</dt><dd>{account.isEmailVerified ? "Подтверждена" : "Не подтверждена"}</dd></div>
              <div><dt>Дата регистрации</dt><dd>{formatAccountDate(account.createdAt)}</dd></div>
              <div><dt>Последний вход</dt><dd>{formatAccountDate(account.lastLoginAt)}</dd></div>
            </dl>
          </section>
          <AccountEmail account={account} emailConfirm={actions.emailConfirm} emailRequest={actions.emailRequest} />
        </>
      )}
      <AccountPassword action={actions.password} />
      <AccountSessions action={actions.sessions} userId={userId} />
      <DeleteAccount action={actions.accountDelete} />
    </div>
  );
}
