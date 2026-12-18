import { useMutation, useQueryClient } from "@tanstack/react-query";

import { accountOptions, accountPath, sessionsOptions, type AccountInfo, } from "@/entities/user-settings";
import { api } from "@/shared/api/http";
import { authKeys, clearAuthSession, type AuthUser, } from "@/shared/model/auth";
import { profileKeys, type UserProfile } from "@/shared/model/profile";

export function useAccountActions(userId: string) {
  const client = useQueryClient();
  const key = accountOptions(userId).queryKey;
  const sessionsKey = sessionsOptions(userId).queryKey;
  const scope = { id: `account-settings-${userId}` };

  const password = useMutation({
    gcTime: 0,
    scope,
    mutationFn: async (fields: {
      currentPassword: string;
      newPassword: string;
    }) => api.put(`${accountPath}/password`, fields),
    onSuccess: () => {
      void client.invalidateQueries({ queryKey: sessionsKey });
    },
  });

  const emailRequest = useMutation({
    gcTime: 0,
    scope,
    mutationFn: async (fields: {
      newEmail: string;
      currentPassword: string;
    }) => api.post(`${accountPath}/email`, fields),
    onSettled: async () => {
      await client.invalidateQueries({ queryKey: key });
    },
  });

  const emailConfirm = useMutation({
    gcTime: 0,
    scope,
    mutationFn: async (token: string) =>
      (
        await api.post<AccountInfo>(`${accountPath}/email/confirm`, {
          token,
        })
      ).data,
    onSuccess: async (account) => {
      await client.cancelQueries({ queryKey: key });
      client.setQueryData(key, account);
      client.setQueryData<AuthUser | null>(authKeys.me, (user) =>
        user?.id === userId ? { ...user, email: account.email } : user,
      );
      client.setQueryData<UserProfile>(profileKeys.me, (profile) =>
        profile?.id === userId ? { ...profile, email: account.email } : profile,
      );
      void client.invalidateQueries({ queryKey: profileKeys.me });
    },
  });

  const sessions = useMutation({
    scope,
    mutationFn: async () =>
      (await api.delete<{ revokedCount: number }>(`${accountPath}/sessions`))
        .data,
    onSuccess: async () => {
      await client.cancelQueries({ queryKey: sessionsKey });
      await client.invalidateQueries({ queryKey: sessionsKey });
    },
  });

  const accountDelete = useMutation({
    gcTime: 0,
    scope,
    mutationFn: async (fields: { password: string; confirmation: string }) =>
      api.delete(accountPath, { data: fields }),
    onSuccess: () => clearAuthSession(client),
  });

  return { password, emailRequest, emailConfirm, sessions, accountDelete };
}
