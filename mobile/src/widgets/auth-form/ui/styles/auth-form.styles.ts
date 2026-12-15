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
  external: {
    gap: spacing[4],
  },
  methods: {
    flexDirection: "row",
    gap: spacing[2],
  },
  providers: {
    flexDirection: "row",
    gap: spacing[2],
  },
  method: {
    flex: 1,
    alignItems: "center",
    justifyContent: "center",
    gap: spacing[1],
    minHeight: sizes.buttonXl,
    paddingVertical: spacing[2],
    paddingHorizontal: spacing[1],
    borderWidth: sizes.borderThin,
    borderColor: colors.glassBorder,
    borderRadius: radius.lg,
  },
  methodActive: {
    borderColor: colors.lime500,
  },
  methodText: {
    color: colors.textSecondary,
    fontSize: fontSize.xs,
    fontFamily: fontFamily.medium,
    lineHeight: lineHeight(fontSize.xs, lineHeightRatio.snug),
    textAlign: "center",
  },
  methodTextActive: {
    color: colors.lime400,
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
  submitText: {
    color: colors.textInverse,
    fontSize: fontSize.sm,
    fontFamily: fontFamily.semibold,
    lineHeight: lineHeight(fontSize.sm, lineHeightRatio.normal),
  },
  edit: {
    flexDirection: "row",
    alignItems: "center",
    alignSelf: "flex-start",
    gap: spacing[2],
    minHeight: sizes.buttonSm,
  },
  editText: {
    color: colors.textSecondary,
    fontSize: fontSize.xs,
    fontFamily: fontFamily.semibold,
    lineHeight: lineHeight(fontSize.xs, lineHeightRatio.normal),
  },
  separator: {
    flexDirection: "row",
    alignItems: "center",
    gap: spacing[3],
  },
  separatorLine: {
    flex: 1,
    height: sizes.borderThin,
    backgroundColor: colors.glassBorder,
  },
  separatorText: {
    color: colors.textSecondary,
    fontSize: fontSize.xs,
    fontFamily: fontFamily.regular,
    lineHeight: lineHeight(fontSize.xs, lineHeightRatio.normal),
  },
  provider: {
    flex: 1,
    alignItems: "center",
    justifyContent: "center",
    minHeight: sizes.buttonMd,
    borderWidth: sizes.borderThin,
    borderColor: colors.glassBorder,
    borderRadius: radius.lg,
    backgroundColor: colors.graphite950,
  },
  providerText: {
    color: colors.textPrimary,
    fontSize: fontSize.sm,
    fontFamily: fontFamily.semibold,
    lineHeight: lineHeight(fontSize.sm, lineHeightRatio.normal),
  },
  notice: {
    color: colors.textSecondary,
    fontSize: fontSize.xs,
    fontFamily: fontFamily.regular,
    lineHeight: lineHeight(fontSize.xs, lineHeightRatio.normal),
  },
});
