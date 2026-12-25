import { useMutation, useQueryClient, type QueryKey } from "@tanstack/react-query";

import { authKeys, type AuthUser } from "@/shared/model/auth";

export const useSaveSettings = <T>(
  resource: {
    options: (userId: string) => { queryKey: QueryKey };
    update: (fields: Partial<T>) => Promise<T>;
  },
  userId: string,
) => {
  const client = useQueryClient();
  const key = resource.options(userId).queryKey;

  return useMutation({
    mutationFn: (fields: Partial<T>) => {
      if (client.getQueryData<AuthUser | null>(authKeys.me)?.id !== userId) {
        throw new Error("Сессия аккаунта изменилась.");
      }
      return resource.update(fields);
    },
    scope: { id: JSON.stringify(key) },
    onSuccess: async (saved: T) => {
      await client.cancelQueries({ queryKey: key, exact: true });
      if (client.getQueryData<AuthUser | null>(authKeys.me)?.id === userId) {
        client.setQueryData(key, saved);
      }
    },
  });
};
