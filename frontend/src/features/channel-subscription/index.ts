"use client";

import { useMutation, useQueryClient } from "@tanstack/react-query";
import { useRef } from "react";

import { publicChannelOptions, setChannelSubscription } from "@/entities/channel";
import type { WatchPageResponse } from "@/entities/video";

export function useChannelSubscription(channelId: string, viewerId: string | null, subscribed: boolean) {
  const client = useQueryClient();
  const locked = useRef(false);
  const mutation = useMutation({
    mutationFn: (input: { channelId: string; viewerId: string; subscribed: boolean }) =>
      setChannelSubscription(input.channelId, input.subscribed),
    onSuccess: ({ channelId: changedChannelId, subscribersCount, isSubscribed }, input) => {
      const changes = { subscribersCount, isSubscribedByCurrentUser: isSubscribed };
      client.setQueryData(publicChannelOptions(changedChannelId, input.viewerId).queryKey, (previous) =>
        previous && { ...previous, ...changes });
      client.setQueriesData<WatchPageResponse>({ queryKey: ["watch", input.viewerId] }, (previous) =>
        previous?.channel.channelId === changedChannelId
          ? { ...previous, channel: { ...previous.channel, ...changes } }
          : previous);
      void client.invalidateQueries({ queryKey: ["user-library", input.viewerId, "subscriptions"] });
    },
    onSettled: () => { locked.current = false; },
  });

  return {
    ...mutation,
    toggle() {
      if (!viewerId || locked.current) return;
      locked.current = true;
      mutation.mutate({ channelId, viewerId, subscribed: !subscribed });
    },
  };
}
