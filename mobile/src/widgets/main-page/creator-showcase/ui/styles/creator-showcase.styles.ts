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
  card: {
    width: 168,
    gap: spacing[1],
    padding: spacing[4],
    borderWidth: sizes.borderThin,
    borderColor: colors.cardBorder,
    borderRadius: radius.xl,
    backgroundColor: colors.cardBackground,
  },
  cardPressed: {
    backgroundColor: colors.cardBackgroundHover,
  },
  avatar: {
    width: sizes.avatarXl,
    height: sizes.avatarXl,
    marginBottom: spacing[2],
    borderRadius: radius.circle,
    backgroundColor: colors.surfaceTertiary,
  },
  name: {
    color: colors.textPrimary,
    fontSize: fontSize.sm,
    fontFamily: fontFamily.semibold,
    lineHeight: lineHeight(fontSize.sm, lineHeightRatio.snug),
  },
  channel: {
    color: colors.textSecondary,
    fontSize: fontSize.xs,
    fontFamily: fontFamily.regular,
    lineHeight: lineHeight(fontSize.xs, lineHeightRatio.snug),
  },
});
