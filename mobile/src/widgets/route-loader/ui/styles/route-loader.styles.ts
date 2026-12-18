import { StyleSheet } from "react-native";

import { colors } from "@/shared/config/theme";

export const styles = StyleSheet.create({
  track: {
    position: "absolute",
    top: 0,
    left: 0,
    right: 0,
    zIndex: 100,
    overflow: "hidden",
    height: 2,
    backgroundColor: colors.glassWhite12,
  },
  line: {
    height: "100%",
  },
});
