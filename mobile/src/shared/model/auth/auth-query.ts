import { queryOptions, type QueryClient, useMutation, useQuery, useQueryClient, } from "@tanstack/react-query";

import { authApi, type AuthUser, type LoginInput, type RegisterInput, } from "@/shared/api/auth-api";

import { ApiError, readStoredSession, setAccessToken, } from "@/shared/api/http";

export const authKeys = { me: ["auth", "me"] as const, };

const TOKEN_EXPIRY_SKEW_MS = 30_000;

function isTokenFresh(expiresAt: string | null) {
  if (!expiresAt) return false;

  const timestamp = Date.parse(expiresAt);
  return Number.isFinite(timestamp) && timestamp > Date.now() + TOKEN_EXPIRY_SKEW_MS;
}

const restoreSession = async ({ signal }: { signal: AbortSignal }): Promise<AuthUser | null> => {
  const stored = await readStoredSession();
  signal.throwIfAborted();
  if (stored.signedOut) return null;

  try {
    if (stored.token && isTokenFresh(stored.expiresAt)) {
      setAccessToken(stored.token, stored.expiresAt);
      return await authApi.me(signal);
    }
    const session = await authApi.refresh();
    signal.throwIfAborted();
    return session.user;
  } catch (error) {
    if (error instanceof ApiError && (error.status === 401 || error.status === 403)) {
      setAccessToken(null);
      return null;
    }
    throw error;
  }
};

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
    onSuccess: async (session) => {
      setAccessToken(session.accessToken, session.expiresAt);
      await queryClient.cancelQueries();
      queryClient.removeQueries({ predicate: (query) => query.queryKey[0] !== "auth" });
      queryClient.setQueryData(authKeys.me, session.user);
    },
  });
}

export function useRegisterMutation() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (input: RegisterInput) => authApi.register(input),
    onSuccess: async (session) => {
      setAccessToken(session.accessToken, session.expiresAt);
      await queryClient.cancelQueries();
      queryClient.removeQueries({ predicate: (query) => query.queryKey[0] !== "auth" });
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
    mutationFn: () => {
      const revocation = authApi.logout();
      clearAuthSession(queryClient);
      return revocation;
    },
  });
}
