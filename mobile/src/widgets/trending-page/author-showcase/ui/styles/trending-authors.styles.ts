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
  section: {
    gap: spacing[4],
  },
  heading: {
    gap: spacing[1],
  },
  title: {
    color: colors.textPrimary,
    fontSize: fontSize["2xl"],
    fontFamily: fontFamily.bold,
    lineHeight: lineHeight(fontSize["2xl"], lineHeightRatio.tight),
    letterSpacing: tracking(fontSize["2xl"], letterSpacingEm.tight),
  },
  description: {
    color: colors.textSecondary,
    fontSize: fontSize.sm,
    lineHeight: lineHeight(fontSize.sm, lineHeightRatio.normal),
  },
  listContent: {
    gap: spacing[3],
    paddingRight: spacing[4],
  },
});
