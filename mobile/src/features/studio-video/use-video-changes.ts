import { useMutation, useQueryClient } from "@tanstack/react-query";

import { channelKeys } from "@/entities/channel";
import { studioVideoKeys, studioVideoPath, type StudioVideo, type VideoFields,  } from "@/entities/video/studio";
import { api } from "@/shared/api/http";

export function useUpdateStudioVideo(userId: string, id: string) {
  const client = useQueryClient();
  const key = studioVideoKeys.detail(userId, id);

  return useMutation({
    mutationFn: async (fields: VideoFields) =>
      (await api.put<StudioVideo>(studioVideoPath(id), fields)).data,
    onSuccess: async (video) => {
      await client.cancelQueries({ queryKey: key });
      client.setQueryData(key, video);
      void client.invalidateQueries({
        queryKey: studioVideoKeys.lists(userId),
      });
    },
  });
}

export function useDeleteStudioVideo(userId: string) {
  const client = useQueryClient();

  return useMutation({
    mutationFn: async (id: string) => {
      await api.delete(studioVideoPath(id));
    },
    onSuccess: (_, id) => {
      client.removeQueries({
        queryKey: studioVideoKeys.detail(userId, id),
      });
      void client.invalidateQueries({
        queryKey: studioVideoKeys.lists(userId),
      });
      void client.invalidateQueries({
        queryKey: channelKeys.stats(userId),
      });
    },
  });
}
