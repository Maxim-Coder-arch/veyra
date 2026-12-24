"use client";

import { Trash2 } from "lucide-react";
import { useRouter } from "next/navigation";
import { useState, type FormEvent } from "react";

import type { useAccountActions } from "@/features/user-settings/use-account-actions";
import { Modal } from "@/shared/ui/modal";
import { workspace } from "@/shared/ui/workspace";

import { AccountFeedback, useAccountFeedback } from "./account-form-feedback";
import styles from "./settings.module.scss";

const confirmationPhrase = "DELETE";

export function DeleteAccount({ action }: { action: ReturnType<typeof useAccountActions>["accountDelete"] }) {
  const router = useRouter();
  const [open, setOpen] = useState(false);
  const [password, setPassword] = useState("");
  const [confirmation, setConfirmation] = useState("");
  const feedback = useAccountFeedback();

  function close() {
    if (action.isPending) return;
    setOpen(false);
    setPassword("");
    setConfirmation("");
    feedback.setStatus(null);
  }

  async function remove(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (action.isPending || confirmation.trim() !== confirmationPhrase || !password) return;

    const deleted = await feedback.submit(
      () => action.mutateAsync({ password, confirmation: confirmation.trim() }),
      "Аккаунт удалён.",
    );
    action.reset();
    if (deleted) router.replace("/");
  }

  return (
    <section className={`${styles.panel} ${styles.dangerPanel}`}>
      <h3>Удаление аккаунта</h3>
      <p className={styles.note}>Профиль, канал, ваши видео и комментарии будут удалены без возможности восстановления.</p>
      <div className={workspace.actions}>
        <button className={workspace.danger} onClick={() => setOpen(true)} type="button"><Trash2 aria-hidden="true" /> Удалить аккаунт</button>
      </div>
      <Modal onClose={close} open={open} title="Удалить аккаунт навсегда?">
        <form aria-busy={action.isPending} className={workspace.form} onSubmit={remove}>
          <label className={workspace.field}>
            Пароль
            <input autoComplete="current-password" onChange={(event) => setPassword(event.target.value)} readOnly={action.isPending} required type="password" value={password} />
          </label>
          <label className={workspace.field}>
            Введите {confirmationPhrase} для подтверждения
            <input autoCapitalize="none" autoComplete="off" onChange={(event) => setConfirmation(event.target.value)} readOnly={action.isPending} required spellCheck={false} value={confirmation} />
          </label>
          <AccountFeedback status={feedback.status} />
          <div className={workspace.actions}>
            <button className={workspace.button} disabled={action.isPending} onClick={close} type="button">Отмена</button>
            <button className={workspace.danger} disabled={action.isPending || confirmation.trim() !== confirmationPhrase || !password} type="submit">
              {action.isPending ? "Удаляем…" : "Удалить навсегда"}
            </button>
          </div>
        </form>
      </Modal>
    </section>
  );
}
