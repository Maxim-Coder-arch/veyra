"use client";

import {
  queryOptions,
  useMutation,
  useQuery,
  useQueryClient,
  type QueryClient,
} from "@tanstack/react-query";
import { useEffect, useState } from "react";

import {
  userApi,
  type UpdateProfileInput,
  type UserProfile,
} from "@/shared/api/user-api";
import { authKeys, type AuthUser } from "@/shared/model/auth";

export const profileKeys = {
  me: ["users", "me"] as const,
  avatar: (avatarUrl: string | null) => ["users", "me", "avatar", avatarUrl] as const,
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
    mutationFn: (file: File) => userApi.uploadAvatar(file),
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

export function useAvatarUrl(avatarUrl: string | null | undefined) {
  const isApiAvatar = Boolean(avatarUrl?.startsWith("/api/"));
  const query = useQuery({
    queryKey: profileKeys.avatar(avatarUrl ?? null),
    queryFn: () => userApi.getAvatar(avatarUrl!),
    enabled: isApiAvatar,
    staleTime: Infinity,
  });

  const [objectUrl, setObjectUrl] = useState<string | null>(null);

  useEffect(() => {
    if (!isApiAvatar || !query.data) {
      setObjectUrl(null);
      return;
    }

    const nextUrl = URL.createObjectURL(query.data);
    setObjectUrl(nextUrl);

    return () => URL.revokeObjectURL(nextUrl);
  }, [isApiAvatar, query.data]);

  if (!avatarUrl) return null;

  return isApiAvatar ? objectUrl : avatarUrl;
}
