"use client";

import { useMutation, useQueryClient } from "@tanstack/react-query";

import { commentKeys } from "@/entities/comment";
import { watchVideoOptions } from "@/entities/video";

export function useCommentAction<Input>(
  videoId: string,
  viewerId: string | null,
  action: (input: Input) => Promise<unknown>,
  updatesTotal = false,
) {
  const client = useQueryClient();

  return useMutation({
    mutationFn: action,
    onSuccess: async () => {
      await Promise.all([
        client.invalidateQueries({ queryKey: commentKeys.video(videoId, viewerId) }),
        updatesTotal && client.invalidateQueries({ queryKey: watchVideoOptions(videoId, viewerId).queryKey, exact: true }),
      ]);
    },
  });
}
