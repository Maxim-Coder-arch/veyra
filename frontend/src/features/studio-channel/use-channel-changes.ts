"use client";

import { useMutation, useQueryClient } from "@tanstack/react-query";

import { channelKeys, publicChannelOptions, type ChannelFields, type ChannelImageKind, type ChannelInfo } from "@/entities/channel";
import { api } from "@/shared/api/http";

type ChannelChange =
  | { action: "update"; fields: ChannelFields }
  | { action: "upload"; kind: ChannelImageKind; file: File }
  | { action: "remove"; kind: ChannelImageKind };

async function changeChannel(change: ChannelChange) {
  if (change.action === "update") {
    return (await api.put<ChannelInfo>("/api/channel/me", change.fields)).data;
  }

  const url = `/api/channel/me/${change.kind}`;
  if (change.action === "remove") {
    return (await api.delete<ChannelInfo>(url)).data;
  }

  const body = new FormData();
  body.append("file", change.file);
  return (await api.post<ChannelInfo>(url, body)).data;
}

export function useChannelChanges(userId: string) {
  const client = useQueryClient();
  const key = channelKeys.current(userId);

  return useMutation({
    mutationFn: changeChannel,
    scope: { id: `studio-channel-${userId}` },
    onSuccess: async (channel) => {
      await client.cancelQueries({ queryKey: key });
      client.setQueryData(key, channel);
      void client.invalidateQueries({ queryKey: publicChannelOptions(channel.id, userId).queryKey });
    },
  });
}
