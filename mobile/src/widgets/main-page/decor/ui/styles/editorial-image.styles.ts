import { StyleSheet } from "react-native";

import { colors, opacity, radius, sizes, spacing } from "@/shared/config/theme";

export const styles = StyleSheet.create({
  image: {
    height: sizes.heroMinHeight / 2,
    marginHorizontal: spacing[4],
    overflow: "hidden",
    borderWidth: sizes.borderThin,
    borderColor: colors.glassBorder,
    borderRadius: radius["2xl"],
    backgroundColor: colors.surface,
  },
  picture: {
    width: "100%",
    height: "100%",
  },
  overlay: {
    ...StyleSheet.absoluteFill,
    opacity: opacity[30],
  },
});
