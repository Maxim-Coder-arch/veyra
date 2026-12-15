import { Image } from "expo-image";
import { ArrowUpRight } from "lucide-react-native";
import { Text, View } from "react-native";

import { VideoLink, type TrendingVideo } from "@/entities/video";
import { colors, sizes } from "@/shared/config/theme";
import { resolveMedia } from "@/shared/lib/media";
import { useFeedPalette } from "@/shared/model/appearance";

import { styles } from "../../styles/editorial-collection-item.styles";

export function EditorialCollectionItem({ video }: { video: TrendingVideo }) {
  const palette = useFeedPalette();

  return (
    <VideoLink
      accessibilityLabel={`${video.title}, ${video.author.name}, ${video.duration}`}
      href={`/video/${video.id}`}
      style={styles.item}
    >
      {(pressed) => (
        <>
          <View style={styles.thumbnail}>
            <Image
              contentFit="cover"
              source={resolveMedia(video.image)}
              style={styles.image}
              transition={200}
            />
          </View>

          <View style={styles.body}>
            <Text
              style={[
                styles.title,
                { color: pressed ? palette.accent : colors.textPrimary },
              ]}
            >
              {video.title}
            </Text>

            <Text style={styles.meta}>
              {video.author.name} · {video.duration}
            </Text>
          </View>

          <ArrowUpRight
            color={pressed ? palette.accent : colors.textTertiary}
            size={sizes.iconSm}
            style={styles.arrow}
          />
        </>
      )}
    </VideoLink>
  );
}
