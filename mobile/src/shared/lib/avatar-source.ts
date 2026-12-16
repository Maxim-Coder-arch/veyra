import type { ImageSource } from "expo-image";

import { apiBaseUrl, getAccessToken } from "@/shared/api/http";

export function getAvatarSource(
  avatarUrl: string | null | undefined,
): ImageSource | null {
  if (!avatarUrl) return null;

  if (/^(https?:|data:|file:|content:|blob:|asset:)/i.test(avatarUrl)) {
    return { uri: avatarUrl };
  }

  const token = getAccessToken();

  return {
    uri: `${apiBaseUrl}${avatarUrl}`,
    headers: token ? { Authorization: `Bearer ${token}` } : undefined,
  };
}
