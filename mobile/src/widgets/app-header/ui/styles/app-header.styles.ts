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
  header: {
    flexDirection: "row",
    alignItems: "center",
    gap: spacing[2],
    paddingHorizontal: spacing[4],
    paddingBottom: spacing[3],
    borderBottomWidth: sizes.borderThin,
    borderBottomColor: colors.borderSubtle,
  },
  brand: {
    flexDirection: "row",
    alignItems: "center",
    gap: spacing[2],
  },
  brandMark: {
    alignItems: "center",
    justifyContent: "center",
    width: sizes.avatarSm,
    height: sizes.avatarSm,
    borderRadius: radius.md,
  },
  brandText: {
    color: colors.textPrimary,
    fontSize: fontSize.xl,
    fontFamily: fontFamily.extrabold,
    lineHeight: lineHeight(fontSize.xl, lineHeightRatio.none),
    letterSpacing: tracking(fontSize.xl, letterSpacingEm.tighter),
  },
  actions: {
    flexDirection: "row",
    alignItems: "center",
    gap: spacing[1],
    marginLeft: "auto",
  },
  iconButton: {
    alignItems: "center",
    justifyContent: "center",
    width: sizes.buttonMd,
    height: sizes.buttonMd,
    borderRadius: radius.pill,
  },
  iconButtonPressed: {
    backgroundColor: colors.glassWhite08,
  },
});
