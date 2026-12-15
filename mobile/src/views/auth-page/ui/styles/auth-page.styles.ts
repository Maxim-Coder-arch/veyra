import { StyleSheet } from "react-native";

import {
  colors,
  fontSize,
  fontFamily,
  letterSpacingEm,
  lineHeight,
  lineHeightRatio,
  spacing,
  tracking,
} from "@/shared/config/theme";

export const styles = StyleSheet.create({
  page: {
    gap: spacing[5],
  },
  heading: {
    gap: spacing[2],
  },
  title: {
    color: colors.textPrimary,
    fontSize: fontSize["4xl"],
    fontFamily: fontFamily.extrabold,
    lineHeight: lineHeight(fontSize["4xl"], lineHeightRatio.tight),
    letterSpacing: tracking(fontSize["4xl"], letterSpacingEm.tighter),
  },
  text: {
    color: colors.textSecondary,
    fontSize: fontSize.sm,
    fontFamily: fontFamily.regular,
    lineHeight: lineHeight(fontSize.sm, lineHeightRatio.normal),
  },
});
