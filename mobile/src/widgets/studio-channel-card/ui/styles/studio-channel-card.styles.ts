import { StyleSheet } from "react-native";

import { colors, fontFamily, fontSize, lineHeight, lineHeightRatio, radius, sizes, spacing, } from "@/shared/config/theme";

export const styles = StyleSheet.create({
  card: {
    overflow: "hidden",
    borderWidth: sizes.borderThin,
    borderColor: colors.border,
    borderRadius: radius.xl,
    backgroundColor: colors.graphite900,
  },
  cover: {
    alignItems: "center",
    justifyContent: "center",
    height: 120,
    overflow: "hidden",
    borderBottomWidth: sizes.borderThin,
    borderBottomColor: colors.border,
    backgroundColor: colors.graphite750,
  },
  coverImage: {
    width: "100%",
    height: "100%",
  },
  content: {
    flexDirection: "row",
    flexWrap: "wrap",
    alignItems: "flex-start",
    justifyContent: "space-between",
    gap: spacing[4],
    padding: spacing[4],
  },
  identity: {
    flexDirection: "row",
    alignItems: "center",
    gap: spacing[3],
    minWidth: 0,
    flexShrink: 1,
  },
  avatar: {
    alignItems: "center",
    justifyContent: "center",
    width: sizes.avatarXl,
    height: sizes.avatarXl,
    overflow: "hidden",
    borderWidth: sizes.borderThin,
    borderColor: colors.border,
    borderRadius: radius.pill,
    backgroundColor: colors.graphite650,
  },
  avatarImage: {
    width: "100%",
    height: "100%",
  },
  avatarText: {
    color: colors.lime500,
    fontSize: fontSize.xl,
    fontFamily: fontFamily.bold,
  },
  copy: {
    gap: spacing[1],
    minWidth: 0,
    flexShrink: 1,
  },
  slug: {
    color: colors.lime500,
    fontSize: fontSize.sm,
    fontFamily: fontFamily.regular,
  },
  name: {
    color: colors.textPrimary,
    fontSize: fontSize.xl,
    fontFamily: fontFamily.bold,
    lineHeight: lineHeight(fontSize.xl, lineHeightRatio.tight),
  },
  description: {
    flexBasis: "100%",
    color: colors.textSecondary,
    fontSize: fontSize.sm,
    fontFamily: fontFamily.regular,
    lineHeight: lineHeight(fontSize.sm, lineHeightRatio.normal),
  },
});
