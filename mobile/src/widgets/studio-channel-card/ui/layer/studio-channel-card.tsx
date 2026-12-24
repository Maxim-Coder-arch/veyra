import { Image } from "expo-image";
import { useRouter } from "expo-router";
import { ImageIcon, Settings2 } from "lucide-react-native";
import { Pressable, Text, View } from "react-native";

import type { ChannelInfo } from "@/entities/channel";
import { colors, sizes } from "@/shared/config/theme";
import { getMediaSource } from "@/shared/lib/media-source";
import { getInitials } from "@/shared/lib/user-initials";
import { workspace } from "@/shared/ui/workspace";

import { styles } from "../styles/studio-channel-card.styles";

export function StudioChannelCard({
  channel,
  preview = false,
}: {
  channel: ChannelInfo;
  preview?: boolean;
}) {
  const router = useRouter();
  const avatar = getMediaSource(channel.avatarUrl);
  const banner = getMediaSource(channel.bannerUrl);

  return (
    <View
      accessibilityLabel={preview ? "Предпросмотр канала" : "Ваш канал"}
      style={styles.card}
    >
      <View style={styles.cover}>
        {banner ? (
          <Image
            contentFit="cover"
            source={banner}
            style={styles.coverImage}
            transition={150}
          />
        ) : (
          <ImageIcon color={colors.textTertiary} size={sizes.iconXl} />
        )}
      </View>

      <View style={styles.content}>
        <View style={styles.identity}>
          <View style={styles.avatar}>
            {avatar ? (
              <Image
                contentFit="cover"
                source={avatar}
                style={styles.avatarImage}
                transition={150}
              />
            ) : (
              <Text style={styles.avatarText}>
                {getInitials(channel.name, channel.slug)}
              </Text>
            )}
          </View>

          <View style={styles.copy}>
            <Text style={styles.slug}>@{channel.slug}</Text>
            <Text style={styles.name}>{channel.name}</Text>
          </View>
        </View>

        {!preview && (
          <Pressable
            accessibilityRole="button"
            onPress={() => router.push("/studio/settings")}
            style={({ pressed }) => [
              workspace.button,
              pressed && workspace.buttonPressed,
            ]}
          >
            <Settings2 color={colors.textPrimary} size={sizes.iconSm} />
            <Text style={workspace.buttonText}>Настроить канал</Text>
          </Pressable>
        )}

        {channel.description && (
          <Text style={styles.description}>{channel.description}</Text>
        )}
      </View>
    </View>
  );
}
