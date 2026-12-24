import { Image } from "expo-image";
import { LinearGradient } from "expo-linear-gradient";
import { Text, View } from "react-native";

import { gradients } from "@/shared/config/theme";
import { resolveMedia } from "@/shared/lib/media";
import { useFeedPalette } from "@/shared/model/appearance";

import type { EditorialFeatureProps } from "../../model/types";

import { EditorialCollectionItem } from "./components/editorial-collection-item";

import { styles } from "../styles/editorial-feature.styles";

export function EditorialFeature({
  eyebrow,
  title,
  description,
  image,
  videos,
  reverse,
}: EditorialFeatureProps) {
  const palette = useFeedPalette();

  const visual = (
    <View style={styles.visual}>
      <Image
        contentFit="cover"
        source={resolveMedia(image)}
        style={styles.image}
        transition={200}
      />

      <LinearGradient
        colors={gradients.overlayHorizontal}
        end={{ x: 1, y: 0 }}
        locations={[0, 1]}
        start={{ x: 0, y: 0 }}
        style={styles.overlay}
      />

      <LinearGradient
        colors={gradients.overlayBottom}
        end={{ x: 0, y: 1 }}
        locations={[0, 0.45, 1]}
        start={{ x: 0, y: 0 }}
        style={styles.overlay}
      />

      <View style={styles.caption}>
        <View style={styles.eyebrow}>
          <View
            style={[styles.eyebrowLine, { backgroundColor: palette.accent }]}
          />
          <Text style={[styles.eyebrowText, { color: palette.accent }]}>
            {eyebrow}
          </Text>
        </View>

        <Text style={styles.title}>{title}</Text>

        <Text style={styles.description}>{description}</Text>
      </View>
    </View>
  );

  const collection = (
    <View style={styles.collection}>
      <Text style={styles.collectionLabel}>В подборке</Text>

      <View style={styles.list}>
        {videos.map((video, index) => (
          <View key={video.id}>
            {index > 0 && <View style={styles.divider} />}
            <EditorialCollectionItem video={video} />
          </View>
        ))}
      </View>
    </View>
  );

  return (
    <View style={styles.feature}>
      {reverse ? collection : visual}
      {reverse ? visual : collection}
    </View>
  );
}
