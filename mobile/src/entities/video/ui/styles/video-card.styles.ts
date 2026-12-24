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
    width: "100%",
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
  thumbnailVertical: {
    aspectRatio: 9 / 16,
  },
  image: {
    width: "100%",
    height: "100%",
  },
  placeholder: { flex: 1, alignItems: "center", justifyContent: "center" },
  avatar: { width: sizes.avatarXs, height: sizes.avatarXs, borderRadius: radius.pill },
  byline: { flexDirection: "row", alignItems: "center", gap: spacing[1] },
  duration: {
    position: "absolute",
    right: spacing[2],
    paddingHorizontal: spacing[2],
    paddingVertical: spacing[1],
    borderRadius: radius.xs,
    backgroundColor: colors.durationBackground,
  },
  durationBottom: {
    bottom: spacing[2],
  },
  durationTop: {
    top: spacing[2],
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
  details: {
    gap: spacing[1],
    paddingHorizontal: spacing[1],
  },
  title: {
    fontSize: fontSize.sm,
    fontFamily: fontFamily.semibold,
    lineHeight: lineHeight(fontSize.sm, lineHeightRatio.snug),
  },
  metadata: {
    flexShrink: 1,
    color: colors.textSecondary,
    fontSize: fontSize.xs,
    lineHeight: lineHeight(fontSize.xs, lineHeightRatio.snug),
  },
});
