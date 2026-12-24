"use client";

import {
  queryOptions,
  type QueryClient,
  useMutation,
  useQuery,
  useQueryClient,
} from "@tanstack/react-query";

import {
  authApi,
  type AuthResponse,
  type AuthUser,
  type LoginInput,
  type RegisterInput,
} from "@/shared/api/auth-api";
import { ApiError, setAccessToken } from "@/shared/api/http";

export const authKeys = {
  me: ["auth", "me"] as const,
};

async function restoreSession(): Promise<AuthUser | null> {
  let session: AuthResponse;

  try {
    session = await authApi.refresh();
  } catch {
    setAccessToken(null);
    return null;
  }

  setAccessToken(session.accessToken);

  try {
    return await authApi.me();
  } catch (error) {
    if (error instanceof ApiError && error.status === 401) {
      setAccessToken(null);
      return null;
    }

    return session.user;
  }
}

export const currentUserQueryOptions = queryOptions({
  queryKey: authKeys.me,
  queryFn: restoreSession,
  retry: false,
  refetchOnWindowFocus: false,
  staleTime: Infinity,
});

export function useCurrentUser() {
  return useQuery(currentUserQueryOptions);
}

export function useLoginMutation() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (input: LoginInput) => authApi.login(input),
    onSuccess: (session) => {
      setAccessToken(session.accessToken);
      queryClient.setQueryData(authKeys.me, session.user);
    },
  });
}

export function useRegisterMutation() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (input: RegisterInput) => authApi.register(input),
    onSuccess: (session) => {
      setAccessToken(session.accessToken);
      queryClient.setQueryData(authKeys.me, session.user);
    },
  });
}

export function clearAuthSession(queryClient: QueryClient) {
  setAccessToken(null);
  queryClient.setQueryData(authKeys.me, null);
  queryClient.removeQueries({
    predicate: (query) => query.queryKey[0] !== authKeys.me[0],
  });
}

export function useLogoutMutation() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: () => authApi.logout(),
    onSettled: () => clearAuthSession(queryClient),
  });
}
