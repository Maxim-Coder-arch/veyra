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
  toolbar: {
    gap: spacing[3],
    paddingVertical: spacing[4],
    borderBottomWidth: sizes.borderThin,
    borderBottomColor: colors.borderSubtle,
  },
  topicsContent: {
    gap: spacing[1],
    paddingRight: spacing[4],
  },
  topic: {
    minHeight: sizes.buttonSm,
    justifyContent: "center",
    paddingHorizontal: spacing[3],
    borderBottomWidth: sizes.borderThin,
    borderBottomColor: colors.transparent,
  },
  topicText: {
    fontSize: fontSize.sm,
    fontFamily: fontFamily.medium,
    lineHeight: lineHeight(fontSize.sm, lineHeightRatio.snug),
  },
  controls: {
    flexDirection: "row",
    flexWrap: "wrap",
    gap: spacing[2],
  },
});
