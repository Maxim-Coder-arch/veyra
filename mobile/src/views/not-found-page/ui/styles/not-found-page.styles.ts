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
  page: {
    alignItems: "flex-start",
    justifyContent: "center",
    gap: spacing[4],
    paddingHorizontal: spacing[4],
    paddingVertical: spacing[16],
    backgroundColor: colors.blackSoft,
  },
  code: {
    fontSize: fontSize["6xl"],
    fontFamily: fontFamily.extrabold,
    lineHeight: lineHeight(fontSize["6xl"], lineHeightRatio.none),
    letterSpacing: tracking(fontSize["6xl"], letterSpacingEm.tighter),
  },
  title: {
    color: colors.textPrimary,
    fontSize: fontSize["3xl"],
    fontFamily: fontFamily.bold,
    lineHeight: lineHeight(fontSize["3xl"], lineHeightRatio.tight),
    letterSpacing: tracking(fontSize["3xl"], letterSpacingEm.tight),
  },
  text: {
    color: colors.textSecondary,
    fontSize: fontSize.sm,
    fontFamily: fontFamily.regular,
    lineHeight: lineHeight(fontSize.sm, lineHeightRatio.normal),
  },
  action: {
    alignItems: "center",
    justifyContent: "center",
    minHeight: sizes.buttonMd,
    paddingHorizontal: spacing[4],
    borderRadius: radius.lg,
  },
  actionText: {
    color: colors.textInverse,
    fontSize: fontSize.sm,
    fontFamily: fontFamily.semibold,
    lineHeight: lineHeight(fontSize.sm, lineHeightRatio.normal),
  },
});
