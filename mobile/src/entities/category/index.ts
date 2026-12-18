import { queryOptions } from "@tanstack/react-query";

import { api } from "@/shared/api/http";

export interface Category {
  id: string;
  name: string;
  description: string | null;
}

export const categoriesOptions = queryOptions({
  queryKey: ["categories"],
  queryFn: async ({ signal }) =>
    (await api.get<Category[]>("/api/category", { signal })).data,
  staleTime: 300_000,
});
