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
  card: {
    width: 232,
    gap: spacing[1],
    padding: spacing[5],
    borderWidth: sizes.borderThin,
    borderColor: colors.borderSubtle,
    borderRadius: radius.xl,
    backgroundColor: colors.surface,
  },
  cardPressed: {
    borderColor: colors.borderStrong,
    backgroundColor: colors.cardBackgroundHover,
  },
  top: {
    flexDirection: "row",
    alignItems: "flex-start",
    justifyContent: "space-between",
    gap: spacing[3],
    marginBottom: spacing[3],
  },
  avatar: {
    width: sizes.avatarXl,
    height: sizes.avatarXl,
    borderRadius: radius.circle,
    backgroundColor: colors.surfaceTertiary,
  },
  name: {
    color: colors.textPrimary,
    fontSize: fontSize.md,
    fontFamily: fontFamily.semibold,
    lineHeight: lineHeight(fontSize.md, lineHeightRatio.snug),
    letterSpacing: tracking(fontSize.md, letterSpacingEm.tight),
  },
  channel: {
    fontSize: fontSize.xs,
    fontFamily: fontFamily.semibold,
    lineHeight: lineHeight(fontSize.xs, lineHeightRatio.snug),
  },
  bio: {
    marginTop: spacing[2],
    color: colors.textSecondary,
    fontSize: fontSize.sm,
    lineHeight: lineHeight(fontSize.sm, lineHeightRatio.normal),
  },
});
