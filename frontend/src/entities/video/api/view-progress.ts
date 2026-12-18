import { api } from "@/shared/api/http";

export interface ViewProgressPayload {
  sessionId: string;
  watchedSeconds: number;
}

export interface ViewProgressResponse {
  viewId: string;
  sessionId: string;
  watchedSeconds: number;
  isQualified: boolean;
  isCompleted: boolean;
}

export async function sendViewProgress(
  videoId: string,
  payload: ViewProgressPayload,
  signal?: AbortSignal,
): Promise<ViewProgressResponse> {
  const { data } = await api.post<ViewProgressResponse>(
    `/api/videos/${encodeURIComponent(videoId)}/views/progress`,
    payload,
    { signal },
  );

  return data;
}
