import { StyleSheet } from "react-native";

import { colors, fontFamily, fontSize, lineHeight, lineHeightRatio, radius, sizes, spacing, } from "@/shared/config/theme";

export const styles = StyleSheet.create({
  shell: {
    flex: 1,
    backgroundColor: colors.graphite950,
  },
  header: {
    flexDirection: "row",
    alignItems: "center",
    justifyContent: "space-between",
    gap: spacing[3],
    paddingHorizontal: spacing[4],
    paddingVertical: spacing[3],
    borderBottomWidth: sizes.borderThin,
    borderBottomColor: colors.border,
    backgroundColor: colors.graphite900,
  },
  brandRow: {
    flexDirection: "row",
    alignItems: "center",
    gap: spacing[2],
  },
  mark: {
    alignItems: "center",
    justifyContent: "center",
    width: sizes.iconXl,
    height: sizes.iconXl,
    borderRadius: radius.md,
    backgroundColor: colors.lime500,
  },
  brand: {
    color: colors.textPrimary,
    fontSize: fontSize.lg,
    fontFamily: fontFamily.bold,
  },
  brandStrong: {
    color: colors.lime500,
  },
  exit: {
    alignItems: "center",
    justifyContent: "center",
    width: sizes.buttonSm,
    height: sizes.buttonSm,
    borderRadius: radius.md,
  },
  identity: {
    flexDirection: "row",
    alignItems: "center",
    gap: spacing[2],
    paddingHorizontal: spacing[4],
    paddingTop: spacing[3],
  },
  avatar: {
    alignItems: "center",
    justifyContent: "center",
    width: sizes.avatarMd,
    height: sizes.avatarMd,
    overflow: "hidden",
    borderRadius: radius.pill,
    backgroundColor: colors.graphite650,
  },
  avatarImage: {
    width: "100%",
    height: "100%",
  },
  avatarInitials: {
    color: colors.lime500,
    fontSize: fontSize.sm,
    fontFamily: fontFamily.bold,
  },
  identityText: {
    flex: 1,
    minWidth: 0,
  },
  identityName: {
    color: colors.textPrimary,
    fontSize: fontSize.sm,
    fontFamily: fontFamily.semibold,
  },
  identitySlug: {
    color: colors.textSecondary,
    fontSize: fontSize.xs,
    fontFamily: fontFamily.regular,
  },
  navigation: {
    gap: spacing[1],
    paddingHorizontal: spacing[4],
    paddingVertical: spacing[3],
  },
  navLink: {
    flexDirection: "row",
    alignItems: "center",
    justifyContent: "center",
    gap: spacing[2],
    minHeight: sizes.buttonMd,
    paddingHorizontal: spacing[3],
    borderRadius: radius.md,
  },
  navLinkActive: {
    backgroundColor: colors.glassWhite08,
  },
  navText: {
    color: colors.textSecondary,
    fontSize: fontSize.sm,
    fontFamily: fontFamily.semibold,
  },
  navTextActive: {
    color: colors.lime500,
  },
  body: {
    flex: 1,
  },
  guest: {
    padding: spacing[4],
  },
  detail: {
    color: colors.textSecondary,
    fontSize: fontSize.xs,
    fontFamily: fontFamily.regular,
    lineHeight: lineHeight(fontSize.xs, lineHeightRatio.normal),
  },
});
