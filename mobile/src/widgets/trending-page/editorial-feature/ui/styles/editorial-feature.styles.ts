import { StyleSheet } from "react-native";

import {
  colors,
  fontSize,
  fontFamily,
  letterSpacingEm,
  lineHeight,
  lineHeightRatio,
  radius,
  sizes,
  spacing,
  tracking,
} from "@/shared/config/theme";

export const styles = StyleSheet.create({
  feature: {
    gap: spacing[5],
  },
  visual: {
    position: "relative",
    justifyContent: "flex-end",
    minHeight: sizes.heroMinHeight,
    overflow: "hidden",
    borderRadius: radius["2xl"],
    backgroundColor: colors.graphite800,
  },
  image: {
    ...StyleSheet.absoluteFill,
    width: "100%",
    height: "100%",
  },
  overlay: {
    ...StyleSheet.absoluteFill,
  },
  caption: {
    gap: spacing[3],
    paddingHorizontal: spacing[4],
    paddingVertical: spacing[5],
  },
  eyebrow: {
    flexDirection: "row",
    alignItems: "center",
    gap: spacing[2],
  },
  eyebrowLine: {
    width: spacing[4],
    height: sizes.borderThin,
  },
  eyebrowText: {
    fontSize: fontSize["2xs"],
    fontFamily: fontFamily.bold,
    lineHeight: lineHeight(fontSize["2xs"], lineHeightRatio.snug),
    letterSpacing: tracking(fontSize["2xs"], letterSpacingEm.widest),
    textTransform: "uppercase",
  },
  title: {
    color: colors.textPrimary,
    fontSize: fontSize["2xl"],
    fontFamily: fontFamily.extrabold,
    lineHeight: lineHeight(fontSize["2xl"], lineHeightRatio.none),
    letterSpacing: tracking(fontSize["2xl"], letterSpacingEm.tighter),
  },
  description: {
    color: colors.whiteMuted,
    fontSize: fontSize.sm,
    lineHeight: lineHeight(fontSize.sm, lineHeightRatio.normal),
  },
  collection: {
    gap: spacing[3],
  },
  collectionLabel: {
    color: colors.textTertiary,
    fontSize: fontSize["2xs"],
    fontFamily: fontFamily.bold,
    lineHeight: lineHeight(fontSize["2xs"], lineHeightRatio.snug),
    letterSpacing: tracking(fontSize["2xs"], letterSpacingEm.widest),
    textTransform: "uppercase",
  },
  list: {
    gap: spacing[0],
  },
  divider: {
    height: sizes.borderThin,
    backgroundColor: colors.borderSubtle,
  },
});
