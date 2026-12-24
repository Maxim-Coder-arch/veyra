import { StyleSheet } from "react-native";

import { colors, fontFamily, fontSize, radius, sizes, spacing } from "@/shared/config/theme";

export const styles = StyleSheet.create({
  content: { paddingBottom: spacing[12] },
  body: { paddingHorizontal: spacing[4], gap: spacing[3] },
  title: { color: colors.textPrimary, fontFamily: fontFamily.bold, fontSize: fontSize["2xl"] },
  heading: { color: colors.textPrimary, fontFamily: fontFamily.bold, fontSize: fontSize.lg },
  metaText: { color: colors.textSecondary, fontSize: fontSize.sm },
  author: { color: colors.textPrimary, fontFamily: fontFamily.semibold, fontSize: fontSize.md },
  avatar: { width: sizes.avatarMd, height: sizes.avatarMd, borderRadius: radius.pill, backgroundColor: colors.surfaceTertiary },
  channel: { flexDirection: "row", alignItems: "center", flexWrap: "wrap", justifyContent: "space-between", gap: spacing[2] },
  channelLink: { flexGrow: 1, flexShrink: 1, minHeight: sizes.buttonLg, flexDirection: "row", alignItems: "center", gap: spacing[2] },
  channelName: { flexShrink: 1 },
  actions: { flexDirection: "row", flexWrap: "wrap", gap: spacing[2] },
  button: { minHeight: sizes.buttonLg, alignSelf: "flex-start", alignItems: "center", justifyContent: "center",
    flexDirection: "row", gap: spacing[2], borderRadius: radius.pill, paddingHorizontal: spacing[3], backgroundColor: colors.surfaceTertiary },
  actionText: { color: colors.textPrimary, fontFamily: fontFamily.semibold, fontSize: fontSize.sm },
  inverted: { color: colors.textInverse, fontFamily: fontFamily.semibold, fontSize: fontSize.sm },
  description: { padding: spacing[3], gap: spacing[2], backgroundColor: colors.surfaceSecondary, borderRadius: radius.lg },
  descriptionText: { color: colors.textSecondary, fontSize: fontSize.md },
  section: { gap: spacing[3], paddingTop: spacing[3], borderTopWidth: sizes.borderThin, borderColor: colors.border },
  error: { color: colors.error },
  empty: { color: colors.textSecondary, padding: spacing[4] },
});
