import { StyleSheet } from "react-native";

import {
  colors,
  fontSize,
  fontFamily,
  lineHeight,
  lineHeightRatio,
  radius,
  sizes,
  spacing,
} from "@/shared/config/theme";

export const styles = StyleSheet.create({
  item: {
    flexDirection: "row",
    alignItems: "center",
    gap: spacing[3],
    paddingVertical: spacing[3],
  },
  thumbnail: {
    width: spacing[24],
    aspectRatio: 16 / 9,
    overflow: "hidden",
    borderRadius: radius.lg,
    backgroundColor: colors.cardBackground,
  },
  image: {
    width: "100%",
    height: "100%",
  },
  body: {
    flex: 1,
    gap: spacing[1],
  },
  title: {
    fontSize: fontSize.sm,
    fontFamily: fontFamily.semibold,
    lineHeight: lineHeight(fontSize.sm, lineHeightRatio.snug),
  },
  meta: {
    color: colors.textSecondary,
    fontSize: fontSize.xs,
    lineHeight: lineHeight(fontSize.xs, lineHeightRatio.snug),
  },
  arrow: {
    marginLeft: spacing[1],
  },
});
