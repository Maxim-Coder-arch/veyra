import {
  queryOptions,
  useMutation,
  useQuery,
  useQueryClient,
  type QueryClient,
} from "@tanstack/react-query";

import {
  userApi,
  type AvatarUploadFile,
  type UpdateProfileInput,
  type UserProfile,
} from "@/shared/api/user-api";
import { authKeys, type AuthUser } from "@/shared/model/auth";

export const profileKeys = {
  me: ["users", "me"] as const,
};

export const profileQueryOptions = queryOptions({
  queryKey: profileKeys.me,
  queryFn: userApi.getMe,
  staleTime: 30_000,
});

function toAuthUser(profile: UserProfile): AuthUser {
  return {
    id: profile.id,
    username: profile.username,
    displayName: profile.displayName,
    email: profile.email,
    avatarUrl: profile.avatarUrl,
    description: profile.description,
    createdAt: profile.createdAt,
  };
}

function syncProfile(queryClient: QueryClient, profile: UserProfile) {
  queryClient.setQueryData(profileKeys.me, profile);
  queryClient.setQueryData<AuthUser | null>(authKeys.me, (current) => {
    if (!current) return current;
    return { ...current, ...toAuthUser(profile) };
  });
}

export function useUpdateProfileMutation() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (input: UpdateProfileInput) => userApi.updateMe(input),
    onSuccess: (profile) => syncProfile(queryClient, profile),
  });
}

export function useUploadAvatarMutation() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (file: AvatarUploadFile) => userApi.uploadAvatar(file),
    onSuccess: (profile) => syncProfile(queryClient, profile),
  });
}

export function useDeleteAvatarMutation() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: () => userApi.deleteAvatar(),
    onSuccess: (profile) => syncProfile(queryClient, profile),
  });
}
