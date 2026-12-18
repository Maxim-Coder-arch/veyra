import { StyleSheet } from "react-native";

import {
  colors,
  radius,
  sizes,
  spacing,
} from "@/shared/config/theme";

export const styles = StyleSheet.create({
  editor: {
    gap: spacing[3],
    padding: spacing[3],
    borderWidth: sizes.borderThin,
    borderColor: colors.border,
    borderRadius: radius.xl,
    backgroundColor: colors.graphite900,
  },
  heading: {
    color: colors.textPrimary,
    fontSize: 16,
    fontWeight: "700",
  },
  frame: {
    alignItems: "center",
    justifyContent: "center",
    overflow: "hidden",
    borderWidth: sizes.borderThin,
    borderColor: colors.border,
    borderRadius: radius.lg,
    backgroundColor: colors.graphite750,
  },
  frameAvatar: {
    width: 96,
    height: 96,
    borderRadius: radius.pill,
  },
  frameBanner: {
    width: "100%",
    aspectRatio: 16 / 5,
  },
  image: {
    width: "100%",
    height: "100%",
  },
  actions: {
    flexDirection: "row",
    flexWrap: "wrap",
    gap: spacing[2],
  },
  error: {
    color: colors.error,
    fontSize: 14,
  },
});
