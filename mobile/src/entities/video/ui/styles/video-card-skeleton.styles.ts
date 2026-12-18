import { StyleSheet } from "react-native";

import { spacing } from "@/shared/config/theme";

export const styles = StyleSheet.create({
  card: {
    gap: spacing[2],
  },
  thumbnail: {
    width: "100%",
    aspectRatio: 16 / 9,
  },
  details: {
    gap: spacing[1],
    paddingHorizontal: spacing[1],
  },
  title: {
    width: "80%",
    height: 16,
  },
  meta: {
    width: "50%",
    height: 12,
  },
});
