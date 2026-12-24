import { StyleSheet } from "react-native";

import { colors, fontFamily, fontSize, lineHeight, lineHeightRatio, radius, sizes, spacing, } from "@/shared/config/theme";

export const styles = StyleSheet.create({
  section: {
    gap: spacing[4],
  },
  title: {
    color: colors.textPrimary,
    fontSize: fontSize["3xl"],
    fontFamily: fontFamily.extrabold,
    lineHeight: lineHeight(fontSize["3xl"], lineHeightRatio.tight),
  },
  groups: {
    gap: spacing[5],
  },
  group: {
    gap: spacing[3],
  },
  groupTitle: {
    color: colors.textSecondary,
    fontSize: fontSize.sm,
    fontFamily: fontFamily.semibold,
  },
  cards: {
    gap: spacing[2],
  },
  card: {
    flexDirection: "row",
    alignItems: "center",
    gap: spacing[3],
    padding: spacing[3],
    borderWidth: sizes.borderThin,
    borderColor: colors.borderSubtle,
    borderRadius: radius.xl,
    backgroundColor: colors.graphite950,
  },
  icon: {
    alignItems: "center",
    justifyContent: "center",
    width: sizes.buttonMd,
    height: sizes.buttonMd,
    borderWidth: sizes.borderThin,
    borderColor: colors.glassBorder,
    borderRadius: radius.lg,
    backgroundColor: colors.glassWhite06,
  },
  info: {
    flex: 1,
    gap: spacing[1],
  },
  name: {
    color: colors.textPrimary,
    fontSize: fontSize.lg,
    fontFamily: fontFamily.bold,
  },
  details: {
    color: colors.textSecondary,
    fontSize: fontSize.xs,
    fontFamily: fontFamily.regular,
  },
  status: {
    color: colors.textSecondary,
    fontSize: fontSize.xs,
    fontFamily: fontFamily.regular,
  },
  download: {
    flexDirection: "row",
    alignItems: "center",
    gap: spacing[2],
    minHeight: sizes.buttonSm,
    paddingHorizontal: spacing[3],
    borderRadius: radius.md,
    backgroundColor: colors.lime500,
  },
  downloadText: {
    color: colors.textInverse,
    fontSize: fontSize.sm,
    fontFamily: fontFamily.semibold,
  },
});
