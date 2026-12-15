import { StyleSheet } from "react-native";

import {
  colors,
  fontSize,
  fontFamily,
  lineHeight,
  lineHeightRatio,
  sizes,
  spacing,
} from "@/shared/config/theme";

export const styles = StyleSheet.create({
  bar: {
    flexDirection: "row",
    alignItems: "flex-start",
    paddingHorizontal: spacing[1],
    paddingTop: spacing[2],
    borderTopWidth: sizes.borderThin,
    borderTopColor: colors.borderSubtle,
  },
  item: {
    flex: 1,
    alignItems: "center",
    gap: spacing[1],
    paddingVertical: spacing[1],
    minHeight: sizes.tabBarHeight - spacing[4],
  },
  label: {
    fontSize: fontSize["2xs"],
    fontFamily: fontFamily.medium,
    lineHeight: lineHeight(fontSize["2xs"], lineHeightRatio.snug),
  },
});
