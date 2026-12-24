import { useMutation, useQueryClient } from "@tanstack/react-query";
import { Image } from "expo-image";
import { useRouter } from "expo-router";
import { ThumbsDown, ThumbsUp } from "lucide-react-native";
import { Pressable, Text, View } from "react-native";

import { publicChannelOptions, writeSubscription } from "@/entities/channel";
import { publicVideoKeys } from "@/entities/video/api/keys";
import { writeVideoReaction } from "@/entities/video/api/watch";
import { formatCount } from "@/entities/video/model/presentation";
import type { WatchPage } from "@/entities/video/model/public-video";
import { colors, sizes } from "@/shared/config/theme";
import { getMediaSource } from "@/shared/lib/media-source";
import { useFeedPalette } from "@/shared/model/appearance";
import { getErrorMessage } from "@/shared/ui/workspace";

import { styles } from "../styles/video-page.styles";

export function WatchActions({ page, viewer, authorId }: { page: WatchPage; viewer: string | null; authorId: string }) {
  const router = useRouter();
  const client = useQueryClient();
  const { accent } = useFeedPalette();
  const { channel, video } = page;
  const watchKey = publicVideoKeys.watch(viewer, video.videoId);
  const reaction = useMutation({
    mutationFn: (like: boolean) => writeVideoReaction(video.videoId, like, page.currentUserReaction),
    onSettled: async () => { await client.invalidateQueries({ queryKey: watchKey, exact: true }); },
  });
  const subscription = useMutation({
    mutationFn: () => writeSubscription(channel.channelId, !channel.isSubscribedByCurrentUser),
    onSuccess: async (result) => {
      client.setQueryData<WatchPage>(watchKey, (previous) => previous && ({
        ...previous, channel: { ...previous.channel, isSubscribedByCurrentUser: result.isSubscribed, subscribersCount: result.subscribersCount },
      }));
      await client.invalidateQueries({ queryKey: publicChannelOptions(viewer, channel.channelId).queryKey });
    },
  });
  const signIn = () => router.push("/auth/login");

  return <>
    <View style={styles.channel}>
      <Pressable accessibilityRole="link" style={styles.channelLink} onPress={() => router.push(`/authors/${channel.channelId}`)}>
        <Image source={getMediaSource(channel.channelAvatarUrl)} style={styles.avatar} />
        <View style={styles.channelName}>
          <Text style={styles.author} numberOfLines={2}>{channel.channelName}</Text>
          <Text style={styles.metaText}>{formatCount.format(channel.subscribersCount)} подписчиков</Text>
        </View>
      </Pressable>
      {viewer !== authorId && <Pressable accessibilityRole="button"
        accessibilityState={{ busy: subscription.isPending, disabled: subscription.isPending }}
        style={[styles.button, !channel.isSubscribedByCurrentUser && { backgroundColor: accent }]}
        disabled={subscription.isPending} onPress={() => viewer ? subscription.mutate() : signIn()}>
        <Text style={channel.isSubscribedByCurrentUser ? styles.actionText : styles.inverted}>
          {channel.isSubscribedByCurrentUser ? "Вы подписаны" : "Подписаться"}
        </Text>
      </Pressable>}
    </View>
    <View style={styles.actions}>
      {[true, false].map((like) => {
        const Icon = like ? ThumbsUp : ThumbsDown;
        const selected = page.currentUserReaction === like;
        return <Pressable key={String(like)} accessibilityRole="button" accessibilityLabel={like ? "Нравится" : "Не нравится"}
          accessibilityState={{ selected, disabled: reaction.isPending }} disabled={reaction.isPending}
          style={styles.button} onPress={() => viewer ? reaction.mutate(like) : signIn()}>
          <Icon color={selected ? accent : colors.textPrimary} size={sizes.iconMd} />
          <Text style={styles.actionText}>{formatCount.format(like ? page.likesCount : page.dislikesCount)}</Text>
        </Pressable>;
      })}
    </View>
    {(subscription.isError || reaction.isError) && <Text accessibilityRole="alert" style={styles.error}>
      {getErrorMessage(subscription.error ?? reaction.error)}
    </Text>}
  </>;
}
