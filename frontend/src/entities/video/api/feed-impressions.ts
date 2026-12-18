import { api } from "@/shared/api/http";

export interface FeedImpressionItem {
  videoId: string;
  position: number;
}

export interface FeedImpressionsPayload {
  feedSessionId: string;
  items: FeedImpressionItem[];
}

export interface FeedImpressionsResponse {
  acceptedCount: number;
  ignoredCount: number;
}

export async function sendFeedImpressions(
  payload: FeedImpressionsPayload,
  signal?: AbortSignal,
): Promise<FeedImpressionsResponse> {
  const { data } = await api.post<FeedImpressionsResponse>("/api/feed/impressions", payload, { signal });

  return data;
}
