import { Image } from "expo-image";

import { Text, View } from "react-native";

import { getAvatarSource } from "@/shared/lib/avatar-source";

import { getInitials } from "@/shared/lib/user-initials";

import type { AuthUser } from "@/shared/model/auth";

import { styles } from "../../styles/app-header.styles";

interface AccountAvatarProps {
  user: AuthUser;
  large?: boolean;
}

export function AccountAvatar({ user, large = false }: AccountAvatarProps) {
  const source = getAvatarSource(user.avatarUrl);

  return (
    <View style={large ? styles.popoverAvatar : styles.avatar}>
      {source ? (
        <Image
          contentFit="cover"
          source={source}
          style={styles.avatarImage}
          transition={150}
        />
      ) : (
        <Text style={large ? styles.popoverAvatarText : styles.avatarText}>
          {getInitials(user.displayName, user.username)}
        </Text>
      )}
    </View>
  );
}
