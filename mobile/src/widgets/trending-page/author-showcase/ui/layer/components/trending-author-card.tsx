import { Image } from "expo-image";
import { useRouter } from "expo-router";
import { ArrowUpRight } from "lucide-react-native";
import { Pressable, Text, View } from "react-native";

import type { Creator } from "@/entities/creator";
import { colors, sizes } from "@/shared/config/theme";
import { resolveMedia } from "@/shared/lib/media";
import { useFeedPalette } from "@/shared/model/appearance";

import { styles } from "../../styles/trending-author-card.styles";

export function TrendingAuthorCard({ creator }: { creator: Creator }) {
  const router = useRouter();
  const palette = useFeedPalette();

  return (
    <Pressable
      accessibilityLabel={`${creator.name} — ${creator.channel}`}
      accessibilityRole="link"
      onPress={() => router.push(`/authors/${creator.id}`)}
      style={({ pressed }) => [styles.card, pressed && styles.cardPressed]}
    >
      {({ pressed }) => (
        <>
          <View style={styles.top}>
            <Image
              contentFit="cover"
              source={resolveMedia(creator.avatar)}
              style={styles.avatar}
              transition={150}
            />

            <ArrowUpRight
              color={pressed ? palette.accent : colors.textTertiary}
              size={sizes.iconMd}
            />
          </View>

          <Text style={styles.name}>{creator.name}</Text>

          <Text style={[styles.channel, { color: palette.accent }]}>
            {creator.channel}
          </Text>

          <Text style={styles.bio} numberOfLines={3}>
            {creator.description}
          </Text>
        </>
      )}
    </Pressable>
  );
}
