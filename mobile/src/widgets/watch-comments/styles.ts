import { StyleSheet } from "react-native";

import { colors, fontFamily, fontSize, radius, sizes, spacing } from "@/shared/config/theme";

export const styles = StyleSheet.create({
  section: { borderTopWidth: sizes.borderThin, borderColor: colors.border, paddingTop: spacing[2], gap: spacing[3] },
  heading: { color: colors.textPrimary, fontFamily: fontFamily.bold, fontSize: fontSize.lg },
  button: { minHeight: sizes.buttonLg, flexDirection: "row", alignItems: "center", gap: spacing[2], alignSelf: "flex-start",
    paddingHorizontal: spacing[2], borderRadius: radius.md, backgroundColor: colors.surfaceTertiary },
  action: { color: colors.textPrimary, fontFamily: fontFamily.semibold, fontSize: fontSize.sm },
  body: { color: colors.textPrimary, fontSize: fontSize.sm },
  meta: { color: colors.textSecondary, fontSize: fontSize.xs },
  error: { color: colors.error },
  form: { gap: spacing[2] },
  row: { flexDirection: "row", gap: spacing[2] },
  comment: { borderTopWidth: sizes.borderThin, borderColor: colors.border, paddingTop: spacing[3], gap: spacing[3] },
  text: { flex: 1, gap: spacing[1] },
  actions: { flexDirection: "row", flexWrap: "wrap", alignItems: "center", gap: spacing[2] },
  branch: { marginLeft: spacing[3], paddingLeft: spacing[2], borderLeftWidth: sizes.borderThin, borderColor: colors.border },
  avatar: { width: sizes.avatarSm, height: sizes.avatarSm, borderRadius: radius.circle, backgroundColor: colors.surfaceTertiary },
  input: { padding: spacing[2], backgroundColor: colors.surfaceTertiary, color: colors.textPrimary, minHeight: sizes.buttonXl,
    borderRadius: radius.md, textAlignVertical: "top" },
});
