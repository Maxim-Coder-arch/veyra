import type { ImageSource } from "expo-image";

import { getMediaSource } from "./media-source";

export function getAvatarSource(
  avatarUrl: string | null | undefined,
): ImageSource | null {
  return getMediaSource(avatarUrl);
}
