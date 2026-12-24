"use client";

import { Check, Save } from "lucide-react";
import { workspace } from "@/shared/ui/workspace";

import styles from "./settings.module.scss";

export function SettingToggle({ label, detail, checked, onChange, disabled }: {
  label: string;
  detail?: string;
  checked: boolean;
  onChange: (value: boolean) => void;
  disabled: boolean;
}) {
  return (
    <label className={styles.settingRow}>
      <span><strong>{label}</strong>{detail && <small>{detail}</small>}</span>
      <input checked={checked} disabled={disabled} onChange={(event) => onChange(event.target.checked)} role="switch" type="checkbox" />
    </label>
  );
}

export function SaveSettings({ busy, dirty, saved, error, reset }: {
  busy: boolean;
  dirty: boolean;
  saved: boolean;
  error: string | null;
  reset: () => void;
}) {
  if (!dirty && !saved && !error) return null;

  return (
    <div className={styles.saveBar}>
      <div>
        {error ? <p className={workspace.error} role="alert">{error}</p> :
          saved ? <p className={workspace.success} role="status">Изменения сохранены.</p> :
          <p>Есть несохранённые изменения</p>}
      </div>
      {dirty && <div className={workspace.actions}>
        <button className={workspace.button} disabled={busy} onClick={reset} type="button">Отменить</button>
        <button className={workspace.primary} disabled={busy} type="submit">
          {saved ? <Check aria-hidden="true" /> : <Save aria-hidden="true" />}
          {busy ? "Сохраняем…" : "Сохранить изменения"}
        </button>
      </div>}
    </div>
  );
}
