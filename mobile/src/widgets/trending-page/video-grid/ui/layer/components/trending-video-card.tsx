import { Image } from "expo-image";
import { Play } from "lucide-react-native";
import { Text, View } from "react-native";

import { VideoLink, type TrendingVideo } from "@/entities/video";
import { colors, sizes } from "@/shared/config/theme";
import { resolveMedia } from "@/shared/lib/media";
import { useFeedPalette } from "@/shared/model/appearance";

import { styles } from "../../styles/trending-video-card.styles";

export function TrendingVideoCard({ video }: { video: TrendingVideo }) {
  const { author, duration, image, title, views } = video;
  const palette = useFeedPalette();

  return (
    <VideoLink
      accessibilityLabel={`${title}, ${author.name}, ${duration}${views ? `, ${views}` : ""}`}
      href={`/video/${video.id}`}
      style={styles.card}
    >
      {(pressed) => (
        <>
          <View style={styles.thumbnail}>
            <Image
              contentFit="cover"
              source={resolveMedia(image)}
              style={styles.image}
              transition={200}
            />

            <View style={styles.duration}>
              <Text style={styles.durationText}>{duration}</Text>
            </View>

            {pressed && (
              <View style={styles.play}>
                <Play
                  color={colors.textPrimary}
                  fill={colors.textPrimary}
                  size={sizes.iconSm}
                />
              </View>
            )}
          </View>

          <View style={styles.body}>
            <Text
              style={[
                styles.title,
                { color: pressed ? palette.accent : colors.textPrimary },
              ]}
            >
              {title}
            </Text>

            <View style={styles.author}>
              <Image
                contentFit="cover"
                source={resolveMedia(author.avatar)}
                style={styles.avatar}
                transition={150}
              />

              <View style={styles.authorText}>
                <Text style={styles.authorName}>{author.name}</Text>

                {views && <Text style={styles.views}>{views}</Text>}
              </View>
            </View>
          </View>
        </>
      )}
    </VideoLink>
  );
}
