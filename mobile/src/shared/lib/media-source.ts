import type { ImageSource } from "expo-image";

import { apiBaseUrl, getAccessToken } from "@/shared/api/http";

export function getMediaSource(
  url: string | null | undefined,
): ImageSource | null {
  if (!url) return null;

  if (/^(https?:|data:|file:|content:|blob:|asset:)/i.test(url)) {
    return { uri: url };
  }

  const token = getAccessToken();

  return {
    uri: `${apiBaseUrl}${url}`,
    headers: token ? { Authorization: `Bearer ${token}` } : undefined,
  };
}
