import { Image } from "expo-image";
import { useRouter } from "expo-router";
import { Pressable, Text } from "react-native";

import { resolveMedia } from "@/shared/lib/media";

import type { CreatorCardProps } from "../../../model/type";

import { styles } from "../../styles/creator-showcase.styles";

export function CreatorCard({ creator }: CreatorCardProps) {
  const router = useRouter();

  return (
    <Pressable
      accessibilityLabel={`${creator.name} — ${creator.channel}`}
      accessibilityRole="link"
      onPress={() => router.push(`/authors/${creator.id}`)}
      style={({ pressed }) => [styles.card, pressed && styles.cardPressed]}
    >
      <Image
        contentFit="cover"
        source={resolveMedia(creator.avatar)}
        style={styles.avatar}
        transition={150}
      />

      <Text style={styles.name}>{creator.name}</Text>

      <Text style={styles.channel}>{creator.channel}</Text>
    </Pressable>
  );
}
