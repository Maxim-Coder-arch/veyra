import { queryOptions } from "@tanstack/react-query";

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
  contentType: string;
  fileSize: number;
}

const root = "/api/videos/uploads";
const sessionPath = (id: string) => `${root}/${encodeURIComponent(id)}`;

export const uploadApi = {
  create: async (payload: CreateUpload) =>
    (await api.post<UploadSession>(root, payload, { timeout: 30_000 })).data,
  list: async (signal: AbortSignal) =>
    (await api.get<UploadSummary[]>(`${root}/my`, { signal, timeout: 30_000 })).data,
  state: async (id: string, signal: AbortSignal) =>
    (await api.get<UploadSession>(sessionPath(id), { signal, timeout: 30_000 })).data,
  urls: async (id: string, partNumbers: number[], signal: AbortSignal) =>
    (await api.post<PartUrl[]>(`${sessionPath(id)}/parts/urls`, { partNumbers }, { signal, timeout: 30_000 })).data,
  complete: async (id: string) =>
    (
      await api.post<UploadSession>(`${sessionPath(id)}/complete`, undefined, {
        adapter: "fetch",
        fetchOptions: { keepalive: true },
      })
    ).data,
  cancel: async (id: string) => {
    await api.delete(sessionPath(id), { timeout: 30_000 });
  },
};

export const uploadListOptions = (userId: string) =>
  queryOptions({
    queryKey: ["studio", userId, "uploads"] as const,
    queryFn: ({ signal }) => uploadApi.list(signal),
    enabled: Boolean(userId),
  });
