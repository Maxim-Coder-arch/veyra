import { StyleSheet } from "react-native";

import { colors, fontSize, lineHeight, lineHeightRatio, spacing } from "@/shared/config/theme";

export const styles = StyleSheet.create({
  content: {
    gap: spacing[8],
    paddingBottom: spacing[16],
  },
  body: {
    gap: spacing[8],
    paddingHorizontal: spacing[4],
  },
  empty: {
    paddingVertical: spacing[8],
    color: colors.textSecondary,
    fontSize: fontSize.sm,
    lineHeight: lineHeight(fontSize.sm, lineHeightRatio.normal),
  },
});
