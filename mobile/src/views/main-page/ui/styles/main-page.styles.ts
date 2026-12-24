import { StyleSheet } from "react-native";

import { colors, fontFamily, fontSize, radius, sizes, spacing } from "@/shared/config/theme";

export const styles = StyleSheet.create({
  content: { paddingTop: spacing[4], paddingBottom: spacing[12] },
  loading: { padding: spacing[4], gap: spacing[5] },
  header: { gap: spacing[6], paddingBottom: spacing[4] },
  heading: { paddingHorizontal: spacing[4] },
  title: { color: colors.textPrimary, fontFamily: fontFamily.bold, fontSize: fontSize["2xl"] },
  item: { flex: 1, paddingHorizontal: spacing[4], paddingBottom: spacing[5], minWidth: 0 },
  horizontalCard: { width: sizes.videoCardWidth },
  shortCard: { width: sizes.shortCardWidth },
  author: { width: sizes.shortCardWidth, gap: spacing[1], paddingVertical: spacing[2] },
  avatar: { width: sizes.avatarLg, height: sizes.avatarLg, borderRadius: radius.circle, backgroundColor: colors.surfaceTertiary },
  label: { color: colors.textPrimary, fontFamily: fontFamily.semibold, fontSize: fontSize.sm },
  meta: { color: colors.textSecondary, fontSize: fontSize.xs },
  empty: { color: colors.textSecondary, padding: spacing[4], fontSize: fontSize.sm },
});
