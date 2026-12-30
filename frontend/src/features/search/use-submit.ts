import { useQueryClient } from "@tanstack/react-query";
import { useEffect, useRef, useState } from "react";
import { ApiError } from "@/shared/api/http";
import { searchApi } from "./api";
import { guestHistory, normalize } from "./guest-history";
import type { Preferences } from "./preferences";
import { suggestionKey } from "./use-suggestions";

export function useSubmit(viewer: string, preferences: Preferences) {
  const client = useQueryClient();
  const active = useRef<AbortController | null>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");

  useEffect(() => () => active.current?.abort(), []);

  function cancel() {
    active.current?.abort();
    active.current = null;
    setBusy(false);
    setError("");
  }

  async function submit(query: string) {
    if (active.current || !normalize(query)) return false;
    const controller = new AbortController();
    active.current = controller;
    setBusy(true);
    setError("");
    const types = preferences.mode === "custom" ? preferences.types : undefined;
    try {
      const results = await searchApi.execute(query, types, controller.signal);
      if (controller.signal.aborted) return false;
      if (viewer === "guest") guestHistory.record(query);
      client.setQueryData(["search", "results", viewer, query, types], results);
      const queryKey = suggestionKey(viewer);
      client.removeQueries({ queryKey, type: "inactive" });
      void client.invalidateQueries({ queryKey });
      return true;
    } catch (reason) {
      if (!controller.signal.aborted) {
        setError(reason instanceof ApiError ? reason.message : "Поиск временно недоступен.");
      }
      return false;
    } finally {
      if (active.current === controller) {
        active.current = null;
        setBusy(false);
      }
    }
  }

  return { busy, error, submit, cancel };
}
