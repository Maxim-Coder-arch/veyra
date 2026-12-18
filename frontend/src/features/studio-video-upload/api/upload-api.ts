import { queryOptions } from "@tanstack/react-query";

import type { VideoContentType } from "@/entities/video";
import type { VideoVisibility } from "@/entities/video/studio";
import { api } from "@/shared/api/http";

export type UploadStatus = "Initiated" | "Uploading" | "Completing" | "Completed" | "Cancelled" | "Expired" | "Failed";

export interface UploadSummary {
  id: string;
  videoId: string;
  status: UploadStatus;
  fileName: string;
  fileSize: number;
  createdAt: string;
  expiresAt: string;
}

export interface UploadSession extends UploadSummary {
  contentType: string;
  partSize: number;
  totalParts: number;
  completedAt: string | null;
  uploadedParts: { partNumber: number; size: number }[];
}

export interface PartUrl {
  partNumber: number;
  url: string;
  expiresAt: string;
}

export interface CreateUpload {
  title: string;
  categoryId: string;
  visibility: VideoVisibility;
  fileName: string;
  contentType: VideoContentType;
  mimeType: string;
  fileSize: number;
}

const root = "/api/videos/uploads";
const sessionPath = (id: string) => `${root}/${encodeURIComponent(id)}`;

export const uploadApi = {
  async create(payload: CreateUpload) {
    return (await api.post<UploadSession>(root, payload, { timeout: 30_000 })).data;
  },
  async list(signal: AbortSignal) {
    return (await api.get<UploadSummary[]>(`${root}/my`, { signal, timeout: 30_000 })).data;
  },
  async state(id: string, signal: AbortSignal) {
    return (await api.get<UploadSession>(sessionPath(id), { signal, timeout: 30_000 })).data;
  },
  async urls(id: string, partNumbers: number[], signal: AbortSignal) {
    return (await api.post<PartUrl[]>(`${sessionPath(id)}/parts/urls`, { partNumbers }, { signal, timeout: 30_000 })).data;
  },
  async complete(id: string) {
    // Let the server finish its transition even if the user reloads or leaves Studio.
    return (await api.post<UploadSession>(`${sessionPath(id)}/complete`, undefined, {
      adapter: "fetch",
      fetchOptions: { keepalive: true },
    })).data;
  },
  async cancel(id: string) {
    await api.delete(sessionPath(id), { timeout: 30_000 });
  },
};

export function uploadListOptions(userId: string) {
  return queryOptions({
    queryKey: ["studio", userId, "uploads"] as const,
    queryFn: ({ signal }) => uploadApi.list(signal),
    enabled: Boolean(userId),
  });
}
