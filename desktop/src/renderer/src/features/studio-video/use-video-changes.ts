import { useMutation, useQueryClient, type QueryClient } from "@tanstack/react-query";

import { channelKeys } from "@/entities/channel";
import { studioVideoKeys, studioVideoPath, type StudioVideo, type VideoFields } from "@/entities/video/studio";
import { api } from "@/shared/api/http";

const updateStudioVideoCache = async (client: QueryClient, userId: string, video: StudioVideo) => {
  const key = studioVideoKeys.detail(userId, video.id);
  await client.cancelQueries({ queryKey: key });
  client.setQueryData(key, video);
  void client.invalidateQueries({ queryKey: studioVideoKeys.lists(userId) });
};

export const useUpdateStudioVideo = (userId: string, id: string) => {
  const client = useQueryClient();
  return useMutation({
    scope: { id: `studio-video-${id}` },
    mutationFn: async (fields: VideoFields) =>
      (await api.put<StudioVideo>(studioVideoPath(id), fields)).data,
    onSuccess: (video) => updateStudioVideoCache(client, userId, video),
  });
};

export const useStudioCoverMutation = (userId: string, id: string | null) => {
  const client = useQueryClient();

  return useMutation({
    scope: { id: `studio-video-${id}` },
    mutationFn: async ({ file, onProgress }: { file: File | null; onProgress?: (percent: number) => void }) => {
      if (!id) throw new Error("Сначала создайте черновик видео.");
      const path = `${studioVideoPath(id)}/thumbnail`;
      if (!file) return (await api.delete<StudioVideo>(path)).data;

      const body = new FormData();
      body.append("file", file);
      return (await api.post<StudioVideo>(path, body, {
        onUploadProgress: ({ loaded, total }) => {
          if (total) onProgress?.(Math.min(99, Math.floor(loaded / total * 100)));
        },
      })).data;
    },
    onSuccess: async (video) => {
      await updateStudioVideoCache(client, userId, video);
      await client.invalidateQueries({ queryKey: studioVideoKeys.thumbnail(userId, video.id) });
    },
    onError: () => {
      if (id) void client.invalidateQueries({ queryKey: studioVideoKeys.detail(userId, id) });
    },
  });
};

export const useDeleteStudioVideo = (userId: string) => {
  const client = useQueryClient();

  return useMutation({
    mutationFn: async (id: string) => {
      await api.delete(studioVideoPath(id));
    },
    onSuccess: (_, id) => {
      client.removeQueries({ queryKey: studioVideoKeys.detail(userId, id) });
      void client.invalidateQueries({ queryKey: studioVideoKeys.lists(userId) });
      void client.invalidateQueries({ queryKey: channelKeys.stats(userId) });
    },
  });
};
