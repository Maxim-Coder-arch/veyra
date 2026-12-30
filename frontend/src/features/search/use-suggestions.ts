import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useEffect, useState } from "react";
import { ApiError } from "@/shared/api/http";
import { searchApi } from "./api";
import type { Suggestion } from "./contracts";
import { guestHistory, guestSuggestions, normalize } from "./guest-history";

export const suggestionKey = (viewer: string) => ["search", "suggestions", viewer] as const;

export function useSuggestions(viewer: string, input: string, open: boolean) {
  const client = useQueryClient();
  const guest = viewer === "guest";
  const prefix = normalize(input);
  const target = open && prefix.length >= 2 ? prefix : "";
  const [delayed, setDelayed] = useState("");

  useEffect(() => {
    if (!target) {
      setDelayed("");
      return;
    }
    const timer = setTimeout(() => setDelayed(target), 275);
    return () => clearTimeout(timer);
  }, [target]);

  const key = suggestionKey(viewer);
  const history = useQuery({
    queryKey: [...key, "history"],
    enabled: open && (guest || !prefix),
    retry: false,
    queryFn: async ({ signal }): Promise<Suggestion[]> => {
      if (guest) return guestSuggestions(guestHistory.read(), "", []);
      return (await searchApi.history(signal)).map(item => ({
        query: item.query, source: "history", historyId: item.id,
      }));
    },
  });
  const remote = useQuery({
    queryKey: [...key, "prefix", target],
    enabled: !!target && delayed === target,
    retry: false,
    queryFn: ({ signal }) => searchApi.suggestions(target, signal),
  });
  const removal = useMutation({
    mutationFn: async (id?: string) => {
      if (guest) return guestHistory.remove(id);
      try {
        await searchApi.remove(id);
      } catch (error) {
        if (!(id && error instanceof ApiError && error.status === 404)) throw error;
      }
    },
    onSuccess: async () => {
      await client.cancelQueries({ queryKey: key });
      client.removeQueries({ queryKey: key, type: "inactive" });
      await client.invalidateQueries({ queryKey: key });
    },
  });

  const popular = target && delayed === target ? remote.data ?? [] : [];
  const items = guest
    ? guestSuggestions((history.data ?? []).map(item => item.query), prefix, popular)
    : prefix ? popular : history.data ?? [];
  const current = prefix ? remote : history;

  return {
    items,
    removal,
    pending: !!target && delayed !== target || (!prefix || !!target) && current.isPending,
    failed: (!prefix || !!target) && current.isError,
  };
}
