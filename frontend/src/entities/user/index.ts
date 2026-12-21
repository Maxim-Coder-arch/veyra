import { queryOptions } from "@tanstack/react-query";

import { api } from "@/shared/api/http";

export interface PublicUser {
  id: string;
  username: string;
  displayName: string;
  avatarUrl: string | null;
  description: string | null;
  createdAt: string;
}

export const publicUserOptions = (userId: string, viewerId: string | null) =>
  queryOptions({
    queryKey: ["public-user", viewerId, userId],
    queryFn: async ({ signal }) =>
      (await api.get<PublicUser>(`/api/user/${encodeURIComponent(userId)}`, { signal })).data,
    enabled: Boolean(userId),
    staleTime: 30_000,
    retry: false,
  });
