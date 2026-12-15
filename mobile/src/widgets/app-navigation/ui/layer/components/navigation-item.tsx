import { Pressable, Text } from "react-native";

import { colors, sizes } from "@/shared/config/theme";
import { useFeedPalette } from "@/shared/model/appearance";

import type { NavigationItemProps } from "../../../models/types";

import { styles } from "../../styles/feed-navigation.styles";

export function NavigationItem({
  destination,
  active,
  onPress,
}: NavigationItemProps) {
  const palette = useFeedPalette();
  const Icon = destination.icon;
  const color = active ? palette.accent : colors.textSecondary;

  return (
    <Pressable
      accessibilityLabel={destination.label}
      accessibilityRole="button"
      accessibilityState={{ selected: active }}
      onPress={onPress}
      style={styles.item}
    >
      <Icon color={color} size={sizes.iconMd} />

      <Text style={[styles.label, { color }]} numberOfLines={1}>
        {destination.label}
      </Text>
    </Pressable>
  );
}
