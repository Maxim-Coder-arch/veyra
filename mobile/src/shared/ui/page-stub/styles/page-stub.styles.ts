import { StyleSheet } from "react-native";

import { colors, fontFamily, fontSize, lineHeight, lineHeightRatio, spacing, } from "@/shared/config/theme";

export const styles = StyleSheet.create({
  page: {
    gap: spacing[2],
    paddingHorizontal: spacing[4],
    paddingVertical: spacing[8],
  },
  title: {
    color: colors.textPrimary,
    fontSize: fontSize["3xl"],
    fontFamily: fontFamily.bold,
    lineHeight: lineHeight(fontSize["3xl"], lineHeightRatio.tight),
  },
});
