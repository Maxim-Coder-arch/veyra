import { StyleSheet } from "react-native";

import { colors, fontSize, fontFamily, letterSpacingEm, lineHeight, lineHeightRatio, radius, shadows, sizes, spacing, tracking, } from "@/shared/config/theme";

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
  authPlaceholder: {
    width: sizes.buttonMd,
    height: sizes.buttonMd,
    borderRadius: radius.pill,
    backgroundColor: colors.glassWhite06,
  },
  accountTrigger: {
    alignItems: "center",
    justifyContent: "center",
    width: sizes.buttonMd,
    height: sizes.buttonMd,
    borderRadius: radius.pill,
  },
  avatar: {
    alignItems: "center",
    justifyContent: "center",
    width: sizes.buttonMd,
    height: sizes.buttonMd,
    overflow: "hidden",
    borderRadius: radius.pill,
    backgroundColor: colors.glassWhite08,
  },
  avatarImage: {
    width: "100%",
    height: "100%",
  },
  avatarText: {
    color: colors.textPrimary,
    fontSize: fontSize.xs,
    fontFamily: fontFamily.bold,
    lineHeight: lineHeight(fontSize.xs, lineHeightRatio.none),
  },
  modalRoot: {
    flex: 1,
  },
  popover: {
    position: "absolute",
    width: 244,
    gap: spacing[1],
    padding: spacing[2],
    borderWidth: sizes.borderThin,
    borderColor: colors.glassBorder,
    borderRadius: radius.xl,
    backgroundColor: colors.surfaceOverlay,
    ...shadows.lg,
  },
  popoverIdentity: {
    flexDirection: "row",
    alignItems: "center",
    gap: spacing[3],
    padding: spacing[2],
  },
  popoverText: {
    flex: 1,
    minWidth: 0,
    gap: 2,
  },
  popoverName: {
    color: colors.textPrimary,
    fontSize: fontSize.sm,
    fontFamily: fontFamily.semibold,
    lineHeight: lineHeight(fontSize.sm, lineHeightRatio.snug),
  },
  popoverUsername: {
    color: colors.textSecondary,
    fontSize: fontSize.xs,
    fontFamily: fontFamily.regular,
    lineHeight: lineHeight(fontSize.xs, lineHeightRatio.snug),
  },
  popoverAvatar: {
    alignItems: "center",
    justifyContent: "center",
    width: sizes.avatarLg,
    height: sizes.avatarLg,
    overflow: "hidden",
    borderRadius: radius.circle,
    backgroundColor: colors.glassWhite08,
  },
  popoverAvatarText: {
    color: colors.textPrimary,
    fontSize: fontSize.sm,
    fontFamily: fontFamily.bold,
    lineHeight: lineHeight(fontSize.sm, lineHeightRatio.none),
  },
  popoverDivider: {
    height: sizes.borderThin,
    marginVertical: spacing[1],
    backgroundColor: colors.glassBorderSubtle,
  },
  menuItem: {
    flexDirection: "row",
    alignItems: "center",
    gap: spacing[3],
    minHeight: sizes.buttonMd,
    paddingHorizontal: spacing[2],
    borderRadius: radius.md,
  },
  menuItemPressed: {
    backgroundColor: colors.glassWhite08,
  },
  menuItemText: {
    color: colors.textPrimary,
    fontSize: fontSize.sm,
    fontFamily: fontFamily.medium,
    lineHeight: lineHeight(fontSize.sm, lineHeightRatio.normal),
  },
  menuItemDanger: {
    color: colors.error,
  },
});
