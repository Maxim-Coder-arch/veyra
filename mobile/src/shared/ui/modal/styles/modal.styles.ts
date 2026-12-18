import { StyleSheet } from "react-native";

import { colors, fontFamily, fontSize, lineHeight, lineHeightRatio, radius, shadows, sizes, spacing, } from "@/shared/config/theme";

export const styles = StyleSheet.create({
  backdrop: {
    flex: 1,
    justifyContent: "center",
    paddingHorizontal: spacing[4],
    backgroundColor: colors.glassDark60,
  },
  dialog: {
    width: "100%",
    maxWidth: 480,
    maxHeight: "100%",
    alignSelf: "center",
    overflow: "hidden",
    borderWidth: sizes.borderThin,
    borderColor: colors.glassBorder,
    borderRadius: radius.xl,
    backgroundColor: colors.surfaceElevated,
    ...shadows.lg,
  },
  header: {
    flexDirection: "row",
    alignItems: "center",
    justifyContent: "space-between",
    gap: spacing[3],
    paddingHorizontal: spacing[4],
    paddingTop: spacing[4],
  },
  title: {
    flex: 1,
    color: colors.textPrimary,
    fontSize: fontSize.lg,
    fontFamily: fontFamily.semibold,
    lineHeight: lineHeight(fontSize.lg, lineHeightRatio.snug),
  },
  close: {
    alignItems: "center",
    justifyContent: "center",
    width: sizes.buttonMd,
    height: sizes.buttonMd,
    borderRadius: radius.pill,
  },
  closePressed: {
    backgroundColor: colors.glassWhite08,
  },
  body: {
    gap: spacing[4],
    padding: spacing[4],
  },
});
