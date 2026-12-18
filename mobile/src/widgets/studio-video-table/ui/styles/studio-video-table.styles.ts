import { StyleSheet } from "react-native";

import { colors, fontFamily, fontSize, lineHeight, lineHeightRatio, radius, sizes, spacing, } from "@/shared/config/theme";

export const styles = StyleSheet.create({
  container: {
    gap: spacing[3],
  },
  item: {
    gap: spacing[2],
    padding: spacing[3],
    borderWidth: sizes.borderThin,
    borderColor: colors.border,
    borderRadius: radius.lg,
    backgroundColor: colors.graphite850,
  },
  header: {
    flexDirection: "row",
    alignItems: "center",
    gap: spacing[3],
  },
  thumbnail: {
    alignItems: "center",
    justifyContent: "center",
    width: 80,
    aspectRatio: 16 / 9,
    overflow: "hidden",
    borderRadius: radius.md,
    backgroundColor: colors.graphite750,
  },
  thumbnailImage: {
    width: "100%",
    height: "100%",
  },
  title: {
    flex: 1,
    color: colors.textPrimary,
    fontSize: fontSize.sm,
    fontFamily: fontFamily.semibold,
    lineHeight: lineHeight(fontSize.sm, lineHeightRatio.snug),
  },
  metaRow: {
    flexDirection: "row",
    justifyContent: "space-between",
    gap: spacing[2],
  },
  metaLabel: {
    color: colors.textSecondary,
    fontSize: fontSize.xs,
    fontFamily: fontFamily.regular,
  },
  metaValue: {
    color: colors.textPrimary,
    fontSize: fontSize.xs,
    fontFamily: fontFamily.medium,
    textAlign: "right",
  },
  actions: {
    flexDirection: "row",
    flexWrap: "wrap",
    gap: spacing[2],
  },
  remove: {
    borderColor: colors.error,
  },
});
