import { api } from "@/shared/api/http";
import { parameters, type SearchParameters } from "./parameters";
import type { HistoryItem, SearchResponse, Suggestion } from "./contracts";

const path = "/api/search";

export const searchApi = {
  async execute(q: string, filters: SearchParameters, signal: AbortSignal, cursor: string | null = null) {
    const params = parameters(filters, q);
    params.set("cycles", "2");
    if (cursor) params.set("cursor", cursor);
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
