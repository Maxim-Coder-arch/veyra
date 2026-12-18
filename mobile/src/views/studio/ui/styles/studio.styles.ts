import { StyleSheet } from "react-native";

import { colors, fontFamily, fontSize, lineHeight, lineHeightRatio, radius, sizes, spacing, } from "@/shared/config/theme";

export const styles = StyleSheet.create({
  scroll: {
    flex: 1,
  },
  content: {
    gap: spacing[5],
    paddingHorizontal: spacing[4],
    paddingTop: spacing[4],
    paddingBottom: spacing[16],
  },
  header: {
    gap: spacing[2],
  },
  section: {
    gap: spacing[3],
  },
  sectionTitle: {
    color: colors.textPrimary,
    fontSize: fontSize.xl,
    fontFamily: fontFamily.bold,
    lineHeight: lineHeight(fontSize.xl, lineHeightRatio.snug),
  },
  stats: {
    flexDirection: "row",
    flexWrap: "wrap",
    gap: spacing[3],
  },
  stat: {
    flexGrow: 1,
    flexBasis: "40%",
    gap: spacing[3],
    padding: spacing[4],
    borderWidth: sizes.borderThin,
    borderColor: colors.border,
    borderRadius: radius.xl,
    backgroundColor: colors.graphite900,
  },
  statLabel: {
    flexDirection: "row",
    flexWrap: "wrap",
    alignItems: "center",
    gap: spacing[2],
  },
  statLabelText: {
    color: colors.textSecondary,
    fontSize: fontSize.sm,
    fontFamily: fontFamily.regular,
  },
  statValue: {
    color: colors.textPrimary,
    fontSize: fontSize["2xl"],
    fontFamily: fontFamily.bold,
    lineHeight: lineHeight(fontSize["2xl"], lineHeightRatio.tight),
  },
  filters: {
    gap: spacing[4],
  },
  settings: {
    gap: spacing[4],
  },
  mediaGrid: {
    gap: spacing[4],
  },
  preview: {
    gap: spacing[3],
  },
  pagination: {
    flexDirection: "row",
    alignItems: "center",
    justifyContent: "space-between",
    gap: spacing[3],
  },
  paginationText: {
    flex: 1,
    color: colors.textSecondary,
    fontSize: fontSize.sm,
    fontFamily: fontFamily.regular,
    lineHeight: lineHeight(fontSize.sm, lineHeightRatio.normal),
  },
  paginationActions: {
    flexDirection: "row",
    gap: spacing[2],
  },
  empty: {
    alignItems: "flex-start",
    gap: spacing[3],
    padding: spacing[4],
    borderRadius: radius.md,
    backgroundColor: colors.graphite850,
  },
  emptyTitle: {
    color: colors.textPrimary,
    fontSize: fontSize.md,
    fontFamily: fontFamily.semibold,
  },
});
