import { api } from "@/shared/api/http";

interface VideoReactionResponse {
  id: string;
  videoId: string;
  isLike: boolean;
  createdAt: string;
}

export async function setVideoReaction(videoId: string, isLike: boolean) {
  return (await api.post<VideoReactionResponse>("/api/VideoReaction", { videoId, isLike })).data;
}

export async function removeVideoReaction(id: string) {
  await api.delete(`/api/VideoReaction/${encodeURIComponent(id)}`);
}
