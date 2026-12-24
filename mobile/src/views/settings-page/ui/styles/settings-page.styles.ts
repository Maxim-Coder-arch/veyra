import { StyleSheet } from "react-native";

import { colors, fontFamily, fontSize, lineHeight, lineHeightRatio, radius, sizes, spacing, } from "@/shared/config/theme";

export const styles = StyleSheet.create({
  page: {
    flex: 1,
    gap: spacing[4],
    paddingTop: spacing[4],
  },
  heading: {
    flexDirection: "row",
    flexWrap: "wrap",
    alignItems: "baseline",
    justifyContent: "space-between",
    gap: spacing[2],
    paddingHorizontal: spacing[4],
  },
  title: {
    color: colors.textPrimary,
    fontSize: fontSize["3xl"],
    fontFamily: fontFamily.extrabold,
    lineHeight: lineHeight(fontSize["3xl"], lineHeightRatio.tight),
  },
  username: {
    color: colors.textSecondary,
    fontSize: fontSize.sm,
    fontFamily: fontFamily.regular,
  },
  layout: {
    flex: 1,
    gap: spacing[4],
  },
  navigation: {
    gap: spacing[1],
    paddingHorizontal: spacing[4],
    paddingVertical: spacing[2],
  },
  navLink: {
    flexDirection: "row",
    alignItems: "center",
    gap: spacing[2],
    minHeight: sizes.buttonMd,
    paddingHorizontal: spacing[3],
    borderRadius: radius.md,
    backgroundColor: colors.glassDark40,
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
  content: {
    flex: 1,
    gap: spacing[4],
  },
  sectionHeading: {
    gap: spacing[1],
    paddingHorizontal: spacing[4],
  },
  sectionTitle: {
    color: colors.textPrimary,
    fontSize: fontSize["2xl"],
    fontFamily: fontFamily.bold,
    lineHeight: lineHeight(fontSize["2xl"], lineHeightRatio.tight),
  },
  sectionDescription: {
    color: colors.textSecondary,
    fontSize: fontSize.sm,
    fontFamily: fontFamily.regular,
    lineHeight: lineHeight(fontSize.sm, lineHeightRatio.normal),
  },
  scroll: {
    flex: 1,
  },
  sectionContent: {
    gap: spacing[4],
    paddingHorizontal: spacing[4],
    paddingBottom: spacing[16],
  },
  note: {
    color: colors.textSecondary,
    fontSize: fontSize.sm,
    fontFamily: fontFamily.regular,
    lineHeight: lineHeight(fontSize.sm, lineHeightRatio.normal),
  },
  group: {
    gap: spacing[2],
  },
  groupTitle: {
    color: colors.textPrimary,
    fontSize: fontSize.md,
    fontFamily: fontFamily.bold,
    lineHeight: lineHeight(fontSize.md, lineHeightRatio.snug),
  },
  rows: {
    borderTopWidth: sizes.borderThin,
    borderTopColor: colors.borderSubtle,
  },
  settingRow: {
    flexDirection: "row",
    alignItems: "center",
    justifyContent: "space-between",
    gap: spacing[3],
    paddingVertical: spacing[3],
    borderBottomWidth: sizes.borderThin,
    borderBottomColor: colors.borderSubtle,
  },
  rowText: {
    flex: 1,
    gap: spacing[1],
  },
  rowLabel: {
    color: colors.textPrimary,
    fontSize: fontSize.sm,
    fontFamily: fontFamily.semibold,
    lineHeight: lineHeight(fontSize.sm, lineHeightRatio.snug),
  },
  rowDetail: {
    color: colors.textSecondary,
    fontSize: fontSize.xs,
    fontFamily: fontFamily.regular,
    lineHeight: lineHeight(fontSize.xs, lineHeightRatio.normal),
  },
  selectRow: {
    flexDirection: "row",
    flexWrap: "wrap",
    alignItems: "center",
    justifyContent: "space-between",
    gap: spacing[3],
    paddingVertical: spacing[3],
    borderBottomWidth: sizes.borderThin,
    borderBottomColor: colors.borderSubtle,
  },
  accountFacts: {
    gap: spacing[3],
  },
  fact: {
    gap: spacing[1],
  },
  factLabel: {
    color: colors.textSecondary,
    fontSize: fontSize.sm,
    fontFamily: fontFamily.regular,
  },
  factValue: {
    color: colors.textPrimary,
    fontSize: fontSize.sm,
    fontFamily: fontFamily.semibold,
  },
  sessionList: {
    gap: spacing[3],
  },
  session: {
    gap: spacing[1],
    padding: spacing[3],
    borderWidth: sizes.borderThin,
    borderColor: colors.border,
    borderRadius: radius.md,
  },
  sessionTitle: {
    color: colors.textPrimary,
    fontSize: fontSize.sm,
    fontFamily: fontFamily.semibold,
  },
  sessionMeta: {
    color: colors.textSecondary,
    fontSize: fontSize.xs,
    fontFamily: fontFamily.regular,
    lineHeight: lineHeight(fontSize.xs, lineHeightRatio.normal),
  },
});
