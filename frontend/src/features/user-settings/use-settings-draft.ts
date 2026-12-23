"use client";

import { useRef, useState } from "react";

import { useUnsavedChanges } from "@/shared/lib/unsaved-changes";
import { getErrorMessage } from "@/shared/ui/workspace";

import { useSaveSettings } from "./use-save-settings";

export function useSettingsDraft<T extends object>(
  values: T,
  resource: Parameters<typeof useSaveSettings<T>>[0],
  userId: string,
) {
  const [draft, setDraft] = useState<Partial<T>>({});
  const mutation = useSaveSettings(resource, userId);
  const submitting = useRef(false);

  function setValue<K extends keyof T>(key: K, value: T[K]) {
    if (submitting.current) return;

    setDraft((current) => {
      const updated = { ...current };
      if (value === values[key]) delete updated[key];
      else updated[key] = value;
      return updated;
    });

    mutation.reset();
  }

  const dirty = Object.keys(draft).length > 0;
  useUnsavedChanges(dirty);

  return {
    values: { ...values, ...draft },
    setValue,
    save: () => {
      if (!dirty || submitting.current) return;
      submitting.current = true;
      void mutation.mutateAsync(draft).then(() => setDraft({}), () => undefined)
        .finally(() => { submitting.current = false; });
    },
    reset: () => {
      if (submitting.current) return;
      setDraft({});
      mutation.reset();
    },
    busy: mutation.isPending,
    dirty,
    saved: mutation.isSuccess,
    error: mutation.isError ? getErrorMessage(mutation.error) : null,
  };
}
