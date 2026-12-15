import { StyleSheet } from "react-native";

import {
  colors,
  fontSize,
  fontWeight,
  radius,
  shadows,
  sizes,
  spacing,
} from "@/shared/config/theme";

export const styles = StyleSheet.create({
  select: {
    minWidth: 0,
  },
  trigger: {
    flexDirection: "row",
    alignItems: "center",
    gap: spacing[2],
    minHeight: sizes.buttonMd,
    paddingHorizontal: spacing[3],
    borderWidth: sizes.borderThin,
    borderColor: colors.glassBorder,
    borderRadius: radius.lg,
    backgroundColor: colors.glassWhite04,
  },
  triggerCompact: {
    justifyContent: "center",
    paddingHorizontal: spacing[2],
  },
  value: {
    color: colors.textPrimary,
    fontSize: fontSize.sm,
    fontWeight: fontWeight.medium,
  },
  chevron: {
    marginLeft: spacing[1],
  },
  backdrop: {
    flex: 1,
    backgroundColor: colors.glassDark60,
    justifyContent: "flex-end",
  },
  sheet: {
    gap: spacing[2],
    paddingHorizontal: spacing[4],
    paddingTop: spacing[4],
    borderTopLeftRadius: radius["3xl"],
    borderTopRightRadius: radius["3xl"],
    borderWidth: sizes.borderThin,
    borderColor: colors.glassBorder,
    backgroundColor: colors.surfaceOverlay,
    ...shadows.lg,
  },
  title: {
    color: colors.textTertiary,
    fontSize: fontSize["2xs"],
    fontWeight: fontWeight.bold,
    letterSpacing: fontSize["2xs"] * 0.1,
    textTransform: "uppercase",
  },
  options: {
    gap: spacing[1],
  },
  option: {
    flexDirection: "row",
    alignItems: "center",
    justifyContent: "space-between",
    gap: spacing[2],
    minHeight: sizes.buttonLg,
    paddingHorizontal: spacing[3],
    borderRadius: radius.lg,
  },
  optionActive: {
    backgroundColor: colors.glassWhite06,
  },
  optionLabel: {
    color: colors.textSecondary,
    fontSize: fontSize.md,
    fontWeight: fontWeight.medium,
  },
  optionLabelSelected: {
    color: colors.textPrimary,
  },
});
