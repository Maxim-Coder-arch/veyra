import { api } from "@/shared/api/http";

export interface FeedClickPayload {
  feedSessionId: string;
  videoId: string;
}

export interface FeedClickResponse {
  recorded: boolean;
}

export async function sendFeedClick(
  payload: FeedClickPayload,
  signal?: AbortSignal,
): Promise<FeedClickResponse> {
  const { data } = await api.post<FeedClickResponse>("/api/feed/clicks", payload, { signal });

  return data;
}
