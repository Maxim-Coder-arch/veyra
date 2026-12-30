import { useEffect, useState } from "react";
import { defaults, restorePreferences, type Preferences } from "./preferences";

// Header search remounts when the viewer changes. Never read storage on the server.
export function usePreferences(viewer: string) {
  const key = "veyra-search-settings:" + viewer;
  const [values, setValues] = useState<Preferences | null>(null);

  useEffect(() => {
    try {
      const saved = JSON.parse(window.localStorage.getItem(key) ?? "null");
      setValues(saved?.version === 1 ? restorePreferences(saved.values) : defaults);
    } catch {
      setValues(defaults);
    }
  }, [key]);

  function update(patch: Partial<Preferences>) {
    const next = restorePreferences({ ...values, ...patch });
    setValues(next);
    return save(next);
  }

  function save(next: Preferences) {
    try {
      window.localStorage.setItem(key, JSON.stringify({ version: 1, values: next }));
    } catch {
      // Settings remain available in memory when persistence is blocked.
    }
  }

  return { values: values ?? defaults, ready: values !== null, update };
}
