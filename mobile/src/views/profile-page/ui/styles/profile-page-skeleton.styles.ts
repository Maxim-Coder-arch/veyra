import { StyleSheet } from "react-native";

import { colors, radius, sizes, spacing, } from "@/shared/config/theme";

export const styles = StyleSheet.create({
  scroll: {
    flex: 1,
  },
  content: {
    gap: spacing[6],
    paddingHorizontal: spacing[4],
    paddingTop: spacing[4],
    paddingBottom: spacing[16],
  },
  avatarRow: {
    gap: spacing[4],
  },
  identity: {
    flexDirection: "row",
    alignItems: "center",
    gap: spacing[4],
  },
  avatar: {
    width: sizes.avatar2xl,
    height: sizes.avatar2xl,
    borderRadius: radius.pill,
  },
  identityText: {
    flex: 1,
    gap: spacing[2],
  },
  label: {
    width: 80,
    height: 12,
  },
  name: {
    width: "60%",
    height: 24,
  },
  hint: {
    width: "40%",
    height: 12,
  },
  button: {
    width: 140,
    height: sizes.buttonMd,
  },
  card: {
    gap: spacing[4],
    padding: spacing[4],
    borderWidth: sizes.borderThin,
    borderColor: colors.border,
    borderRadius: radius["2xl"],
    backgroundColor: colors.glassDark40,
  },
  heading: {
    width: "45%",
    height: 20,
  },
  input: {
    width: "100%",
    height: sizes.inputMd,
  },
  textarea: {
    width: "100%",
    height: 104,
  },
  row: {
    flexDirection: "row",
    justifyContent: "space-between",
    alignItems: "center",
    gap: spacing[3],
  },
});
