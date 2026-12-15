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
  content: {
    gap: spacing[5],
    paddingHorizontal: spacing[4],
    paddingTop: spacing[4],
    paddingBottom: spacing[16],
  },
  searchBox: {
    flexDirection: "row",
    alignItems: "center",
    gap: spacing[2],
    minHeight: sizes.inputMd,
    paddingHorizontal: spacing[4],
    borderWidth: sizes.borderThin,
    borderColor: colors.glassBorder,
    borderRadius: radius.pill,
    backgroundColor: colors.glassWhite08,
  },
  input: {
    flex: 1,
    color: colors.textPrimary,
    fontSize: fontSize.md,
    fontFamily: fontFamily.regular,
    lineHeight: lineHeight(fontSize.md, lineHeightRatio.normal),
    paddingVertical: spacing[0],
  },
  title: {
    color: colors.textPrimary,
    fontSize: fontSize["2xl"],
    fontFamily: fontFamily.extrabold,
    lineHeight: lineHeight(fontSize["2xl"], lineHeightRatio.tight),
    letterSpacing: tracking(fontSize["2xl"], letterSpacingEm.tight),
  },
  grid: {
    flexDirection: "row",
    flexWrap: "wrap",
  },
  empty: {
    gap: spacing[2],
  },
  emptyText: {
    color: colors.textSecondary,
    fontSize: fontSize.sm,
    lineHeight: lineHeight(fontSize.sm, lineHeightRatio.normal),
  },
  link: {
    fontSize: fontSize.sm,
    fontFamily: fontFamily.semibold,
    lineHeight: lineHeight(fontSize.sm, lineHeightRatio.normal),
  },
});
