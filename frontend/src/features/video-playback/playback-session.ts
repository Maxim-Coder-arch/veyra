import { queryOptions } from "@tanstack/react-query";

import type { VideoFeedSource } from "@/entities/video";
import { api } from "@/shared/api/http";

import { getAnonymousViewerId } from "./anonymous-viewer";

interface PlaybackSessionResponse {
  sessionId: string;
  videoId: string;
  masterPlaylistUrl: string;
  expiresAt: string;
  preferences?: {
    language: string;
    initialVariantHeight: number | null;
    defaultSubtitlesEnabled: boolean;
    autoplayNextVideo: boolean;
  };
}

export const playbackSessionOptions = (
  videoId: string,
  viewerId: string | null,
  source?: VideoFeedSource,
) =>
  queryOptions({
    queryKey: ["playback-session", viewerId, videoId, source ?? null],
    queryFn: async ({ signal }) => {
      const anonymousViewerId = await getAnonymousViewerId(viewerId);
      const { data } = await api.post<PlaybackSessionResponse>(
        `/api/videos/${encodeURIComponent(videoId)}/playback-sessions`,
        anonymousViewerId ? { anonymousViewerId } : undefined,
        { params: source ? { source } : undefined, signal },
      );
      const expiresAt = Date.parse(data.expiresAt);

      if (
        data.videoId.toLowerCase() !== videoId.toLowerCase() ||
        !data.sessionId ||
        !data.masterPlaylistUrl.startsWith("/api/") ||
        data.masterPlaylistUrl.includes("\\") ||
        !Number.isFinite(expiresAt)
      ) {
        throw new Error("Сервер вернул недействительную сессию воспроизведения.");
      }

      return { sessionId: data.sessionId, src: data.masterPlaylistUrl, expiresAt, preferences: data.preferences };
    },
    gcTime: 0,
    retry: false,
    refetchOnWindowFocus: false,
    refetchOnReconnect: false,
    refetchOnMount: "always",
  });
