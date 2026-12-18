import { Image } from "expo-image";

import { useRouter } from "expo-router";

import { Pressable, ScrollView, Text, View } from "react-native";

import type { FeedVideo } from "@/entities/video";

import { resolveMedia } from "@/shared/lib/media";

import { useFeedPalette } from "@/shared/model/appearance";

import { styles } from "../styles/video-page.styles";

export function VideoPage({ video }: { video: FeedVideo }) {
  const router = useRouter();
  const palette = useFeedPalette();

  return (
    <ScrollView
      contentContainerStyle={styles.content}
      showsVerticalScrollIndicator={false}
    >
      <View style={styles.player}>
        <Image
          contentFit="cover"
          source={resolveMedia(video.image)}
          style={styles.image}
          transition={200}
        />
      </View>

      <Text style={styles.title}>{video.title}</Text>

      <View style={styles.meta}>
        <Pressable
          accessibilityRole="link"
          onPress={() => router.push(`/authors/${video.author.id}`)}
        >
          <Text style={[styles.author, { color: palette.accent }]}>
            {video.author.name}
          </Text>
        </Pressable>

        {video.views && (
          <Text style={styles.metaText}> · {video.views}</Text>
        )}

        {video.duration && (
          <Text style={styles.metaText}> · {video.duration}</Text>
        )}
      </View>

      {video.description && (
        <Text style={styles.description}>{video.description}</Text>
      )}
    </ScrollView>
  );
}
