"use client";

import { ChevronDown, KeyRound } from "lucide-react";
import { useState, type FormEvent } from "react";

import type { useAccountActions } from "@/features/user-settings/use-account-actions";
import { workspace } from "@/shared/ui/workspace";

import { AccountFeedback, useAccountFeedback } from "./account-form-feedback";
import styles from "./settings.module.scss";

export function AccountPassword({ action }: { action: ReturnType<typeof useAccountActions>["password"] }) {
  const [currentPassword, setCurrent] = useState("");
  const [newPassword, setNew] = useState("");
  const [confirmation, setConfirmation] = useState("");
  const feedback = useAccountFeedback();

  async function save(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (action.isPending) return;

    if (!/\p{L}/u.test(newPassword) || !/\p{Nd}/u.test(newPassword) || newPassword.length < 15 || newPassword.length > 128) {
      feedback.setStatus({ kind: "error", message: "Пароль должен содержать от 15 до 128 символов, включая буквы и цифры." });
      return;
    }
    if (newPassword !== confirmation) {
      feedback.setStatus({ kind: "error", message: "Пароли не совпадают." });
      return;
    }

    const saved = await feedback.submit(() => action.mutateAsync({ currentPassword, newPassword }), "Пароль изменён. Остальные сессии завершены.");
    action.reset();
    if (saved) {
      setCurrent("");
      setNew("");
      setConfirmation("");
    }
  }

  return (
    <details className={`${styles.panel} ${styles.disclosure}`}>
      <summary><KeyRound aria-hidden="true" /> Смена пароля <ChevronDown aria-hidden="true" /></summary>
      <form aria-busy={action.isPending} className={styles.disclosureBody} onSubmit={save}>
        <p className={styles.note}>После смены пароля остальные сессии будут завершены. Попытка обновить такую сессию на другом устройстве может потребовать повторного входа и здесь.</p>
        <label className={workspace.field}>
          Текущий пароль
          <input autoComplete="current-password" onChange={(event) => setCurrent(event.target.value)} readOnly={action.isPending} required type="password" value={currentPassword} />
        </label>
        <div className={workspace.field}>
          <label htmlFor="settings-new-password">Новый пароль</label>
          <input aria-describedby="settings-password-hint" autoComplete="new-password" id="settings-new-password" maxLength={128} minLength={15} onChange={(event) => setNew(event.target.value)} readOnly={action.isPending} required type="password" value={newPassword} />
          <small id="settings-password-hint">15–128 символов, включая буквы и цифры.</small>
        </div>
        <label className={workspace.field}>
          Повторите новый пароль
          <input autoComplete="new-password" maxLength={128} onChange={(event) => setConfirmation(event.target.value)} readOnly={action.isPending} required type="password" value={confirmation} />
        </label>
        <AccountFeedback status={feedback.status} />
        <div className={workspace.actions}>
          <button className={workspace.button} disabled={action.isPending} type="submit">{action.isPending ? "Сохраняем…" : "Изменить пароль"}</button>
        </div>
      </form>
    </details>
  );
}
