import { Image } from "expo-image";
import { Play } from "lucide-react-native";
import { Text, View } from "react-native";

import { colors, sizes } from "@/shared/config/theme";
import { resolveMedia } from "@/shared/lib/media";
import { useFeedPalette } from "@/shared/model/appearance";

import type { FeedVideo } from "../../model/types";

import { VideoLink } from "./video-link";

import { styles } from "../styles/video-card.styles";

export function VideoCard({
  video,
  href,
}: {
  video: FeedVideo;
  href?: string;
}) {
  const { author, duration, image, title, views, vertical } = video;
  const palette = useFeedPalette();

  return (
    <VideoLink
      accessibilityLabel={`${title}, ${author.name}, ${duration}${views ? `, ${views}` : ""}`}
      href={href ?? `/video/${video.id}`}
      style={styles.card}
    >
      {(pressed) => (
        <>
          <View style={[styles.thumbnail, vertical && styles.thumbnailVertical]}>
            <Image
              contentFit="cover"
              source={resolveMedia(image)}
              style={styles.image}
              transition={200}
            />

            <View
              style={[
                styles.duration,
                vertical ? styles.durationTop : styles.durationBottom,
              ]}
            >
              <Text style={styles.durationText}>{duration}</Text>
            </View>

            {pressed && (
              <View style={styles.play}>
                <Play color={colors.textPrimary} fill={colors.textPrimary} size={sizes.iconSm} />
              </View>
            )}
          </View>

          <View style={styles.details}>
            <Text style={[styles.title, { color: pressed ? palette.accent : colors.textPrimary }]}>
              {title}
            </Text>

            <Text style={styles.metadata}>
              {author.name}
              {views ? ` · ${views}` : ""}
            </Text>
          </View>
        </>
      )}
    </VideoLink>
  );
}
