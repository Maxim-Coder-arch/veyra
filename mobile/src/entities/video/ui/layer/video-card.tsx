import { Image } from "expo-image";
import { Film, Play } from "lucide-react-native";
import { Text, View } from "react-native";

import { colors, sizes } from "@/shared/config/theme";
import { getMediaSource } from "@/shared/lib/media-source";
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
  const cover = video.remote ? getMediaSource(image) : resolveMedia(image);
  const avatar = getMediaSource(author.avatarUrl);

  return (
    <VideoLink
      accessibilityLabel={`${title}, ${author.name}, ${duration}${views ? `, ${views}` : ""}`}
      href={href ?? `/video/${video.id}`}
      style={styles.card}
    >
      {(pressed) => (
        <>
          <View style={[styles.thumbnail, vertical && styles.thumbnailVertical]}>
            {cover ? <Image contentFit="cover" recyclingKey={video.id} source={cover} style={styles.image} transition={150} />
              : <View style={styles.placeholder}><Film color={colors.textTertiary} size={sizes.iconLg} /></View>}

            {duration && <View
              style={[
                styles.duration,
                vertical ? styles.durationTop : styles.durationBottom,
              ]}
            >
              <Text style={styles.durationText}>{duration}</Text>
            </View>}

            {pressed && (
              <View style={styles.play}>
                <Play color={colors.textPrimary} fill={colors.textPrimary} size={sizes.iconSm} />
              </View>
            )}
          </View>

          <View style={styles.details}>
            <Text numberOfLines={2} style={[styles.title, { color: pressed ? palette.accent : colors.textPrimary }]}>
              {title}
            </Text>

            <View style={styles.byline}>
              {avatar && <Image source={avatar} recyclingKey={author.id} style={styles.avatar} />}
              <Text numberOfLines={2} style={styles.metadata}>{author.name}{views ? ` · ${views}` : ""}</Text>
            </View>
          </View>
        </>
      )}
    </VideoLink>
  );
}
