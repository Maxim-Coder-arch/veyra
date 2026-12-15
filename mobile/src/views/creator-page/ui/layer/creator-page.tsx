import { Image } from "expo-image";
import { useRouter } from "expo-router";
import { ArrowLeft } from "lucide-react-native";
import { Pressable, ScrollView, Text, View } from "react-native";

import type { Creator } from "@/entities/creator";
import { VideoCard, type FeedVideo } from "@/entities/video";

import { colors, sizes, spacing } from "@/shared/config/theme";
import { resolveMedia } from "@/shared/lib/media";
import { useAdaptiveGrid } from "@/shared/lib/use-adaptive-grid";
import { useFeedPalette } from "@/shared/model/appearance";

import { styles } from "../styles/creator-page.styles";

export function CreatorPage({
  creator,
  videos,
}: {
  creator: Creator;
  videos: readonly FeedVideo[];
}) {
  const router = useRouter();
  const palette = useFeedPalette();
  const { handleLayout, itemWidth } = useAdaptiveGrid({
    gap: spacing[3],
    minItemWidth: 160,
  });

  const regularVideos = videos.filter((video) => !video.vertical);
  const shorts = videos.filter((video) => video.vertical);

  return (
    <ScrollView
      contentContainerStyle={styles.content}
      showsVerticalScrollIndicator={false}
    >
      <Pressable
        accessibilityLabel="К авторам"
        accessibilityRole="button"
        onPress={() => router.push({ pathname: "/", params: { section: "creators" } })}
        style={styles.back}
      >
        <ArrowLeft color={colors.textSecondary} size={sizes.iconSm} />
        <Text style={styles.backText}>К авторам</Text>
      </Pressable>

      <View style={styles.profile}>
        <Image
          contentFit="cover"
          source={resolveMedia(creator.avatar)}
          style={styles.avatar}
          transition={150}
        />

        <View style={styles.profileText}>
          <Text style={[styles.channel, { color: palette.accent }]}>
            {creator.channel}
          </Text>

          <Text style={styles.name}>{creator.name}</Text>

          <Text style={styles.description}>{creator.description}</Text>
        </View>
      </View>

      {regularVideos.length > 0 && (
        <View style={styles.section}>
          <Text style={styles.sectionTitle}>Видео</Text>

          <View
            onLayout={handleLayout}
            style={[styles.grid, { columnGap: spacing[3], rowGap: spacing[4] }]}
          >
            {regularVideos.map((video) => (
              <View
                key={video.id}
                style={itemWidth ? { width: itemWidth } : { width: "100%" }}
              >
                <VideoCard video={video} />
              </View>
            ))}
          </View>
        </View>
      )}

      {shorts.length > 0 && (
        <View style={styles.section}>
          <Text style={styles.sectionTitle}>Shorts</Text>

          <View style={styles.shortsRow}>
            {shorts.map((video) => (
              <View key={video.id} style={{ width: sizes.shortCardWidth }}>
                <VideoCard video={video} />
              </View>
            ))}
          </View>
        </View>
      )}
    </ScrollView>
  );
}
