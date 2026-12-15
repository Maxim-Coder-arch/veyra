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
  card: {
    gap: spacing[2],
  },
  thumbnail: {
    position: "relative",
    width: "100%",
    aspectRatio: 16 / 9,
    overflow: "hidden",
    borderWidth: sizes.borderThin,
    borderColor: colors.cardBorder,
    borderRadius: radius.xl,
    backgroundColor: colors.cardBackground,
  },
  image: {
    width: "100%",
    height: "100%",
  },
  duration: {
    position: "absolute",
    right: spacing[2],
    bottom: spacing[2],
    paddingHorizontal: spacing[2],
    paddingVertical: spacing[1],
    borderRadius: radius.xs,
    backgroundColor: colors.durationBackground,
  },
  durationText: {
    color: colors.textPrimary,
    fontSize: fontSize["2xs"],
    fontFamily: fontFamily.semibold,
    lineHeight: lineHeight(fontSize["2xs"], lineHeightRatio.none),
  },
  play: {
    position: "absolute",
    top: "50%",
    left: "50%",
    alignItems: "center",
    justifyContent: "center",
    width: sizes.buttonLg,
    height: sizes.buttonLg,
    marginTop: -sizes.buttonLg / 2,
    marginLeft: -sizes.buttonLg / 2,
    borderWidth: sizes.borderThin,
    borderColor: colors.glassBorder,
    borderRadius: radius.pill,
    backgroundColor: colors.glassDark70,
  },
  body: {
    gap: spacing[2],
    paddingHorizontal: spacing[1],
  },
  title: {
    fontSize: fontSize.sm,
    fontFamily: fontFamily.semibold,
    lineHeight: lineHeight(fontSize.sm, lineHeightRatio.snug),
  },
  author: {
    flexDirection: "row",
    alignItems: "center",
    gap: spacing[2],
  },
  avatar: {
    width: sizes.avatarSm,
    height: sizes.avatarSm,
    borderRadius: radius.circle,
    backgroundColor: colors.surfaceTertiary,
  },
  authorText: {
    flex: 1,
    gap: spacing[0],
  },
  authorName: {
    color: colors.textPrimary,
    fontSize: fontSize.xs,
    fontFamily: fontFamily.semibold,
    lineHeight: lineHeight(fontSize.xs, lineHeightRatio.snug),
  },
  views: {
    color: colors.textTertiary,
    fontSize: fontSize.xs,
    lineHeight: lineHeight(fontSize.xs, lineHeightRatio.snug),
  },
});
