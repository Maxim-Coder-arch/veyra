"use client";

import { ChevronDown, Mail } from "lucide-react";
import { useState, type FormEvent } from "react";

import type { AccountInfo } from "@/entities/user-settings";
import type { useAccountActions } from "@/features/user-settings/use-account-actions";
import { workspace } from "@/shared/ui/workspace";

import { AccountFeedback, useAccountFeedback } from "./account-form-feedback";
import styles from "./settings.module.scss";

type EmailActions = Pick<ReturnType<typeof useAccountActions>, "emailRequest" | "emailConfirm">;

export function AccountEmail({ account, emailRequest, emailConfirm }: { account: AccountInfo } & EmailActions) {
  const [open, setOpen] = useState(Boolean(account.pendingEmail));
  const [newEmail, setNewEmail] = useState("");
  const [currentPassword, setPassword] = useState("");
  const [token, setToken] = useState("");
  const feedback = useAccountFeedback();
  const busy = emailRequest.isPending || emailConfirm.isPending;

  async function request(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (busy) return;

    const sent = await feedback.submit(
      () => emailRequest.mutateAsync({ newEmail: newEmail.trim(), currentPassword }),
      "Код отправлен на новый адрес.",
      "Письмо не отправлено. Сервис отправки временно недоступен.",
    );
    emailRequest.reset();
    setPassword("");
    if (sent) {
      setNewEmail("");
      setToken("");
    }
  }

  async function confirm(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (busy || !token.trim()) return;

    const confirmed = await feedback.submit(() => emailConfirm.mutateAsync(token.trim()), "Электронная почта изменена.");
    emailConfirm.reset();
    if (confirmed) setToken("");
  }

  return (
    <details className={`${styles.panel} ${styles.disclosure}`} open={open} onToggle={(event) => setOpen(event.currentTarget.open)}>
      <summary><Mail aria-hidden="true" /> Смена почты <ChevronDown aria-hidden="true" /></summary>
      <div className={styles.disclosureBody}>
        <p className={styles.note}>Текущий адрес будет действовать, пока вы не введёте код из письма на новый адрес.</p>
        {account.pendingEmail && (
          <form aria-busy={emailConfirm.isPending} className={workspace.form} onSubmit={confirm}>
            <label className={workspace.field}>
              Код для {account.pendingEmail}
              <input autoComplete="one-time-code" onChange={(event) => setToken(event.target.value)} readOnly={busy} required spellCheck={false} value={token} />
            </label>
            <div className={workspace.actions}>
              <button className={workspace.primary} disabled={busy} type="submit">{emailConfirm.isPending ? "Проверяем…" : "Подтвердить почту"}</button>
            </div>
          </form>
        )}

        <form aria-busy={emailRequest.isPending} className={workspace.form} onSubmit={request}>
          <label className={workspace.field}>
            Новая почта
            <input autoComplete="email" onChange={(event) => setNewEmail(event.target.value)} readOnly={busy} required type="email" value={newEmail} />
          </label>
          <label className={workspace.field}>
            Пароль для смены почты
            <input autoComplete="current-password" onChange={(event) => setPassword(event.target.value)} readOnly={busy} required type="password" value={currentPassword} />
          </label>
          <div className={workspace.actions}>
            <button className={workspace.button} disabled={busy} type="submit">{emailRequest.isPending ? "Отправляем…" : "Отправить код"}</button>
          </div>
        </form>
        <AccountFeedback status={feedback.status} />
      </div>
    </details>
  );
}
