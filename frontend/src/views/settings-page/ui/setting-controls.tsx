"use client";

import { Check, Save } from "lucide-react";
import { useState } from "react";

import { getErrorMessage, workspace } from "@/shared/ui/workspace";
import { useSaveSettings } from "@/features/user-settings/use-save-settings";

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
      <input checked={checked} disabled={disabled} onChange={(event) => onChange(event.target.checked)} type="checkbox" />
    </label>
  );
}

export function SaveSettings({ busy, dirty, saved, error }: {
  busy: boolean;
  dirty: boolean;
  saved: boolean;
  error: string | null;
}) {
  return (
    <>
      {error && <p className={workspace.error} role="alert">{error}</p>}
      {saved && <p className={workspace.success} role="status">Изменения сохранены.</p>}
      <div className={workspace.actions}>
        <button className={workspace.primary} disabled={busy || !dirty} type="submit">
          {saved ? <Check aria-hidden="true" /> : <Save aria-hidden="true" />}
          {busy ? "Сохраняем…" : "Сохранить изменения"}
        </button>
      </div>
    </>
  );
}

export function useSettingsDraft<T extends object>(
  values: T,
  resource: Parameters<typeof useSaveSettings<T>>[0],
  userId: string,
) {
  const [draft, setDraft] = useState<Partial<T>>({});
  const mutation = useSaveSettings(resource, userId);

  function setValue<K extends keyof T>(key: K, value: T[K]) {
    if (mutation.isPending) return;

    setDraft((current) => {
      const updated = { ...current };
      if (value === values[key]) delete updated[key];
      else updated[key] = value;
      return updated;
    });

    mutation.reset();
  }

  const dirty = Object.keys(draft).length > 0;
  return {
    values: { ...values, ...draft },
    setValue,
    save: () => {
      if (dirty && !mutation.isPending) {
        mutation.mutate(draft, { onSuccess: () => setDraft({}) });
      }
    },
    busy: mutation.isPending,
    dirty,
    saved: mutation.isSuccess,
    error: mutation.isError ? getErrorMessage(mutation.error) : null,
  };
}
