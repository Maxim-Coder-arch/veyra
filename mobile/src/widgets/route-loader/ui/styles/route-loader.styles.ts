import { StyleSheet } from "react-native";

import {
  colors,
  fontFamily,
  fontSize,
  letterSpacingEm,
  lineHeight,
  lineHeightRatio,
  radius,
  sizes,
  spacing,
  tracking,
} from "@/shared/config/theme";

import { loaderWave } from "../../models/loader.data";

export const styles = StyleSheet.create({
  overlay: {
    ...StyleSheet.absoluteFill,
    zIndex: 110,
    alignItems: "center",
    justifyContent: "center",
    gap: spacing[6],
    overflow: "hidden",
  },
  edge: {
    position: "absolute",
    top: 0,
    left: 0,
    right: 0,
    height: sizes.borderThin,
  },
  wave: {
    flexDirection: "row",
    alignItems: "center",
    gap: loaderWave.barGap,
    height: loaderWave.height,
  },
  bar: {
    width: loaderWave.barWidth,
    height: loaderWave.height,
    borderRadius: radius.pill,
  },
  label: {
    color: colors.textSecondary,
    fontSize: fontSize.xs,
    fontFamily: fontFamily.medium,
    lineHeight: lineHeight(fontSize.xs, lineHeightRatio.normal),
    letterSpacing: tracking(fontSize.xs, letterSpacingEm.widest),
    textTransform: "uppercase",
  },
  announcer: {
    position: "absolute",
    width: 1,
    height: 1,
    opacity: 0,
  },
});
