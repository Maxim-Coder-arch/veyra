import { StyleSheet } from "react-native";

import {
  colors,
  fontSize,
  fontFamily,
  lineHeight,
  lineHeightRatio,
  radius,
  sizes,
  spacing,
} from "@/shared/config/theme";

export const styles = StyleSheet.create({
  access: {
    gap: spacing[5],
  },
  form: {
    gap: spacing[4],
  },
  fields: {
    gap: spacing[3],
  },
  field: {
    gap: spacing[1],
  },
  label: {
    color: colors.textPrimary,
    fontSize: fontSize.sm,
    fontFamily: fontFamily.medium,
    lineHeight: lineHeight(fontSize.sm, lineHeightRatio.normal),
  },
  inputWrap: {
    position: "relative",
  },
  input: {
    width: "100%",
    minHeight: sizes.inputMd,
    paddingHorizontal: spacing[3],
    borderWidth: sizes.borderThin,
    borderColor: colors.glassBorder,
    borderRadius: radius.md,
    backgroundColor: colors.graphite900,
    color: colors.textPrimary,
    fontSize: fontSize.md,
    fontFamily: fontFamily.regular,
    lineHeight: lineHeight(fontSize.md, lineHeightRatio.normal),
  },
  inputReveal: {
    paddingRight: spacing[12],
  },
  inputDisabled: {
    color: colors.textDisabled,
  },
  reveal: {
    position: "absolute",
    top: spacing[1],
    bottom: spacing[1],
    right: spacing[1],
    alignItems: "center",
    justifyContent: "center",
    width: sizes.buttonMd,
    borderRadius: radius.md,
  },
  hint: {
    color: colors.textSecondary,
    fontSize: fontSize.xs,
    fontFamily: fontFamily.regular,
    lineHeight: lineHeight(fontSize.xs, lineHeightRatio.normal),
  },
  submit: {
    flexDirection: "row",
    alignItems: "center",
    justifyContent: "space-between",
    minHeight: sizes.buttonLg,
    paddingHorizontal: spacing[4],
    borderWidth: sizes.borderThin,
    borderColor: colors.lime500,
    borderRadius: radius.lg,
    backgroundColor: colors.lime500,
  },
  submitDisabled: {
    borderColor: colors.textDisabled,
    backgroundColor: colors.textDisabled,
  },
  submitText: {
    color: colors.textInverse,
    fontSize: fontSize.sm,
    fontFamily: fontFamily.semibold,
    lineHeight: lineHeight(fontSize.sm, lineHeightRatio.normal),
  },
  noticeArea: {
    minHeight: fontSize.xs * lineHeightRatio.normal,
  },
  error: {
    paddingVertical: spacing[2],
    paddingHorizontal: spacing[3],
    borderRadius: radius.md,
    backgroundColor: colors.errorBg,
    color: colors.error,
    fontSize: fontSize.xs,
    fontFamily: fontFamily.regular,
    lineHeight: lineHeight(fontSize.xs, lineHeightRatio.normal),
  },
});
