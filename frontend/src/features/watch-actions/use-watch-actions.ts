"use client";

import { useMutation, useQueryClient } from "@tanstack/react-query";
import { useRef } from "react";

import { removeVideoReaction, setVideoReaction, watchVideoOptions, type WatchPageResponse } from "@/entities/video";

export function useWatchReaction(page: WatchPageResponse, viewerId: string | null) {
  const client = useQueryClient();
  const ownReactionId = useRef<string | null>(null);
  const locked = useRef(false);
  const mutation = useMutation({
    mutationFn: async (choice: boolean) => {
      const current = page.currentUserReaction;
      if (current !== choice) {
        const reaction = await setVideoReaction(page.video.videoId, choice);
        ownReactionId.current = reaction.id;
        return reaction.isLike;
      }

      // Watch supplies the reaction value, while the upsert returns the viewer's record ID.
      const id = ownReactionId.current ?? (await setVideoReaction(page.video.videoId, choice)).id;
      await removeVideoReaction(id);
      ownReactionId.current = null;
      return null;
    },
    onSuccess: (reaction) => {
      const queryKey = watchVideoOptions(page.video.videoId, viewerId).queryKey;
      client.setQueryData(queryKey, (previous) => previous && {
        ...previous,
        currentUserReaction: reaction,
        likesCount: Math.max(0, previous.likesCount - Number(previous.currentUserReaction === true) + Number(reaction === true)),
        dislikesCount: Math.max(0, previous.dislikesCount - Number(previous.currentUserReaction === false) + Number(reaction === false)),
      });
      return client.invalidateQueries({ queryKey, exact: true });
    },
    onSettled: (_data, error) => {
      locked.current = false;
      if (error) ownReactionId.current = null;
    },
  });

  return {
    ...mutation,
    choose(choice: boolean) {
      if (!viewerId || locked.current) return;
      locked.current = true;
      mutation.mutate(choice);
    },
  };
}
