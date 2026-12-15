import { StyleSheet } from "react-native";

import {
  colors,
  fontSize,
  fontFamily,
  letterSpacingEm,
  lineHeight,
  lineHeightRatio,
  radius,
  sizes,
  spacing,
  tracking,
} from "@/shared/config/theme";

export const styles = StyleSheet.create({
  marquee: {
    position: "relative",
    paddingVertical: spacing[3],
    borderTopWidth: sizes.borderThin,
    borderBottomWidth: sizes.borderThin,
    borderColor: colors.glassBorderSubtle,
  },
  viewport: {
    overflow: "hidden",
  },
  track: {
    flexDirection: "row",
    alignItems: "center",
  },
  group: {
    flexDirection: "row",
    alignItems: "center",
  },
  phrase: {
    flexDirection: "row",
    alignItems: "center",
    gap: spacing[4],
    paddingRight: spacing[4],
  },
  phraseText: {
    fontSize: fontSize["5xl"],
    fontFamily: fontFamily.extrabold,
    lineHeight: lineHeight(fontSize["5xl"], lineHeightRatio.none),
    letterSpacing: tracking(fontSize["5xl"], letterSpacingEm.tighter),
    textTransform: "uppercase",
  },
  pause: {
    position: "absolute",
    right: spacing[2],
    bottom: spacing[2],
    alignItems: "center",
    justifyContent: "center",
    width: sizes.buttonSm,
    height: sizes.buttonSm,
    borderWidth: sizes.borderThin,
    borderColor: colors.glassBorder,
    borderRadius: radius.pill,
    backgroundColor: colors.glassDark70,
  },
});
