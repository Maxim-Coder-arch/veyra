import { api } from "@/shared/api/http";
import type { HistoryItem, SearchResponse, SearchType, Suggestion } from "./contracts";

const path = "/api/search";

export const searchApi = {
  async execute(q: string, types: readonly SearchType[] | undefined, signal: AbortSignal, limit = 10) {
    const params = new URLSearchParams({ q, limit: String(limit) });
    types?.forEach(type => params.append("types", type));
    return (await api.get<SearchResponse>(path, { params, signal })).data;
  },

  async suggestions(q: string, signal: AbortSignal) {
    return (await api.get<Suggestion[]>(path + "/suggestions", { params: { q }, signal })).data;
  },

  async history(signal: AbortSignal) {
    return (await api.get<HistoryItem[]>(path + "/history", { signal })).data;
  },

  async remove(id?: string, signal?: AbortSignal) {
    const suffix = id === undefined ? "" : "/" + encodeURIComponent(id);
    await api.delete(path + "/history" + suffix, { signal });
  },
};
