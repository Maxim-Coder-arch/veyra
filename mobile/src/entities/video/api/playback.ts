import { queryOptions } from "@tanstack/react-query";

import { api, apiBaseUrl } from "@/shared/api/http";

import type { PlaybackSource } from "../model/public-video";
import { publicVideoKeys } from "./keys";

interface PlaybackSessionDto {
  sessionId: string;
  videoId: string;
  masterPlaylistUrl: string;
  expiresAt: string;
}

export const playbackOptions = (viewer: string | null, id: string, source: PlaybackSource) => queryOptions({
  queryKey: [...publicVideoKeys.viewer(viewer), "playback", id, source],
  queryFn: async ({ signal }) => {
    const { data } = await api.post<PlaybackSessionDto>(
      `/api/videos/${encodeURIComponent(id)}/playback-sessions`, undefined, { params: { source }, signal },
    );
    const playlist = `/api/videos/${id}/playback/${data.sessionId}/master.m3u8`;
    const expiresAt = Date.parse(data.expiresAt);
    if (!/^[\da-f-]{36}$/i.test(data.sessionId) || data.videoId.toLowerCase() !== id.toLowerCase() ||
      data.masterPlaylistUrl.toLowerCase() !== playlist.toLowerCase() || !(expiresAt > Date.now())) {
      throw new Error("Сессия воспроизведения недействительна.");
    }
    return { id: data.sessionId, uri: `${apiBaseUrl}${data.masterPlaylistUrl}`, expiresAt };
  },
  staleTime: Infinity,
  gcTime: 0,
  refetchOnMount: "always",
  refetchOnReconnect: false,
});

interface ViewProgressResponse {
  viewId: string;
  sessionId: string;
  watchedSeconds: number;
  isQualified: boolean;
  isCompleted: boolean;
}

export async function sendViewProgress(id: string, sessionId: string, watchedSeconds: number) {
  return (await api.post<ViewProgressResponse>(`/api/videos/${encodeURIComponent(id)}/views/progress`, {
    sessionId, watchedSeconds,
  })).data;
}
