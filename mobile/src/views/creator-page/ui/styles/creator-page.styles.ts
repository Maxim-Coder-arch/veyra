import { StyleSheet } from "react-native";

import { colors, fontSize, fontFamily, letterSpacingEm, lineHeight, lineHeightRatio, radius, sizes, spacing, tracking, } from "@/shared/config/theme";

export const styles = StyleSheet.create({
  content: {
    gap: spacing[6],
    paddingHorizontal: spacing[4],
    paddingTop: spacing[4],
    paddingBottom: spacing[16],
  },
  back: {
    flexDirection: "row",
    alignItems: "center",
    alignSelf: "flex-start",
    gap: spacing[2],
  },
  more: { minHeight: sizes.buttonLg, alignSelf: "flex-start", justifyContent: "center", paddingHorizontal: spacing[2] },
  backText: {
    color: colors.textSecondary,
    fontSize: fontSize.sm,
    fontFamily: fontFamily.medium,
    lineHeight: lineHeight(fontSize.sm, lineHeightRatio.snug),
  },
  profile: {
    flexDirection: "row",
    alignItems: "center",
    gap: spacing[4],
    padding: spacing[4],
    borderWidth: sizes.borderThin,
    borderColor: colors.glassBorder,
    borderRadius: radius["2xl"],
    backgroundColor: colors.glassDark40,
  },
  avatar: {
    width: sizes.avatar2xl,
    height: sizes.avatar2xl,
    borderRadius: radius.circle,
    backgroundColor: colors.surfaceTertiary,
  },
  profileText: {
    flex: 1,
    gap: spacing[1],
  },
  channel: {
    fontSize: fontSize.xs,
    fontFamily: fontFamily.semibold,
    lineHeight: lineHeight(fontSize.xs, lineHeightRatio.snug),
  },
  name: {
    color: colors.textPrimary,
    fontSize: fontSize["2xl"],
    fontFamily: fontFamily.extrabold,
    lineHeight: lineHeight(fontSize["2xl"], lineHeightRatio.tight),
    letterSpacing: tracking(fontSize["2xl"], letterSpacingEm.tight),
  },
  description: {
    color: colors.textSecondary,
    fontSize: fontSize.sm,
    lineHeight: lineHeight(fontSize.sm, lineHeightRatio.normal),
  },
  section: {
    gap: spacing[3],
  },
  sectionTitle: {
    color: colors.textPrimary,
    fontSize: fontSize.xl,
    fontFamily: fontFamily.bold,
    lineHeight: lineHeight(fontSize.xl, lineHeightRatio.tight),
    letterSpacing: tracking(fontSize.xl, letterSpacingEm.tight),
  },
  grid: {
    flexDirection: "row",
    flexWrap: "wrap",
  },
  shortsRow: {
    flexDirection: "row",
    flexWrap: "wrap",
    gap: spacing[3],
  },
});
