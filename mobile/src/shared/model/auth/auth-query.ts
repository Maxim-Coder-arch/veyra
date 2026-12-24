import { queryOptions, type QueryClient, useMutation, useQuery, useQueryClient, } from "@tanstack/react-query";

import { authApi, type AuthResponse, type AuthUser, type LoginInput, type RegisterInput, } from "@/shared/api/auth-api";

import { ApiError, loadStoredAccessToken, setAccessToken, } from "@/shared/api/http";

export const authKeys = { me: ["auth", "me"] as const, };

const TOKEN_EXPIRY_SKEW_MS = 30_000;

function isTokenFresh(expiresAt: string | null) {
  if (!expiresAt) return false;

  const timestamp = Date.parse(expiresAt);
  return Number.isFinite(timestamp) && timestamp > Date.now() + TOKEN_EXPIRY_SKEW_MS;
}

const fetchCurrentUser = async (
  session: AuthResponse,
): Promise<AuthUser | null> => {
  try {
    return await authApi.me();
  } catch (error) {
    if (error instanceof ApiError && error.status === 401) {
      setAccessToken(null);
      return null;
    }

    return session.user;
  }
};

const restoreSession = async (): Promise<AuthUser | null> => {
  const stored = await loadStoredAccessToken();

  if (stored && isTokenFresh(stored.expiresAt)) {
    setAccessToken(stored.token, stored.expiresAt);

    try {
      return await authApi.me();
    } catch (error) {
      if (!(error instanceof ApiError) || error.status !== 401) {
        setAccessToken(null);
        return null;
      }
    }
  }

  let session: AuthResponse;

  try {
    session = await authApi.refresh();
  } catch {
    setAccessToken(null);
    return null;
  }

  setAccessToken(session.accessToken, session.expiresAt);

  return fetchCurrentUser(session);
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
    onSuccess: (session) => {
      setAccessToken(session.accessToken, session.expiresAt);
      queryClient.setQueryData(authKeys.me, session.user);
    },
  });
}

export function useRegisterMutation() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (input: RegisterInput) => authApi.register(input),
    onSuccess: (session) => {
      setAccessToken(session.accessToken, session.expiresAt);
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
