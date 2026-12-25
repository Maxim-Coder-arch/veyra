import { queryOptions } from "@tanstack/react-query";

import { api } from "@/shared/api/http";
import { normalizeTheme, type FeedTheme } from "@/shared/model/appearance";

export interface PrivacySettings {
  isProfilePublic: boolean;
  isSubscriptionsPublic: boolean;
  isLikedVideosPublic: boolean;
  isWatchHistoryPublic: boolean;
  isDiscoverable: boolean;
}

export interface NotificationSettings {
  newVideosFromSubscriptions: boolean;
  commentReplies: boolean;
  mentions: boolean;
  newSubscribers: boolean;
  liveStreamStarted: boolean;
  systemNotifications: boolean;
  inAppNotifications: boolean;
  emailNotifications: boolean;
}

export const videoQualities = [
  "auto",
  "360p",
  "480p",
  "720p",
  "1080p",
  "1440p",
  "2160p",
] as const;

export interface UserPreferences {
  theme: FeedTheme;
  language: "ru";
  reduceMotion: boolean;
  autoplayNextVideo: boolean;
  autoplayPreviews: boolean;
  defaultVideoQuality: (typeof videoQualities)[number];
  defaultSubtitlesEnabled: boolean;
  previewSoundEnabled: boolean;
}

export interface AccountInfo {
  email: string;
  isEmailVerified: boolean;
  createdAt: string;
  lastLoginAt: string | null;
  pendingEmail: string | null;
}

export interface AccountSession {
  id: string;
  createdAt: string;
  expiresAt: string;
  userAgent: string | null;
  ipAddress: string | null;
  isCurrent: boolean;
}

export const accountPath = "/api/users/me/account";

function settingResource<T>(path: string, normalize: (value: T) => T = (value) => value) {
  function options(userId: string) {
    return queryOptions({
      queryKey: ["user-settings", userId, path] as const,
      queryFn: async ({ signal }) => normalize((await api.get<T>(path, { signal })).data),
      enabled: Boolean(userId),
      staleTime: 30_000,
    });
  }

  return {
    options,
    update: async (fields: Partial<T>) =>
      normalize((await api.put<T>(path, fields)).data),
  };
}

export const privacyResource =
  settingResource<PrivacySettings>("/api/users/me/privacy");
export const notificationsResource =
  settingResource<NotificationSettings>("/api/users/me/notifications/settings");
export const preferencesResource =
  settingResource<UserPreferences>("/api/users/me/preferences", (preferences) => ({
    ...preferences,
    theme: normalizeTheme(preferences.theme),
  }));
export const accountOptions = settingResource<AccountInfo>(accountPath).options;
export const sessionsOptions =
  settingResource<AccountSession[]>(`${accountPath}/sessions`).options;
