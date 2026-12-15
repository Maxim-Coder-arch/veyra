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
  scene: {
    flex: 1,
    backgroundColor: colors.blackSoft,
  },
  content: {
    flexGrow: 1,
    paddingBottom: spacing[10],
  },
  topbar: {
    flexDirection: "row",
    alignItems: "center",
    justifyContent: "space-between",
    gap: spacing[3],
    paddingHorizontal: spacing[4],
    paddingVertical: spacing[4],
  },
  brand: {
    flexDirection: "row",
    alignItems: "center",
    gap: spacing[2],
  },
  brandIcon: {
    alignItems: "center",
    justifyContent: "center",
    width: sizes.buttonMd,
    height: sizes.buttonMd,
    borderRadius: radius.lg,
    backgroundColor: colors.lime500,
  },
  brandText: {
    color: colors.textPrimary,
    fontSize: fontSize["2xl"],
    fontFamily: fontFamily.extrabold,
    lineHeight: lineHeight(fontSize["2xl"], lineHeightRatio.none),
    letterSpacing: tracking(fontSize["2xl"], letterSpacingEm.tighter),
  },
  back: {
    flexDirection: "row",
    alignItems: "center",
    gap: spacing[1],
    minHeight: sizes.buttonMd,
  },
  backText: {
    color: colors.textSecondary,
    fontSize: fontSize.sm,
    fontFamily: fontFamily.regular,
    lineHeight: lineHeight(fontSize.sm, lineHeightRatio.normal),
  },
  artwork: {
    position: "relative",
    justifyContent: "flex-end",
    overflow: "hidden",
    minHeight: spacing[32],
    marginHorizontal: spacing[4],
    borderRadius: radius["3xl"],
    backgroundColor: colors.graphite900,
  },
  artworkImage: {
    ...StyleSheet.absoluteFill,
  },
  artworkGradient: {
    ...StyleSheet.absoluteFill,
  },
  caption: {
    gap: spacing[1],
    padding: spacing[4],
  },
  captionTitle: {
    color: colors.textPrimary,
    fontSize: fontSize["2xl"],
    fontFamily: fontFamily.extrabold,
    lineHeight: lineHeight(fontSize["2xl"], lineHeightRatio.none),
    letterSpacing: tracking(fontSize["2xl"], letterSpacingEm.tighter),
  },
  captionAuthor: {
    color: colors.whiteMuted,
    fontSize: fontSize.sm,
    fontFamily: fontFamily.regular,
    lineHeight: lineHeight(fontSize.sm, lineHeightRatio.normal),
  },
  workspace: {
    paddingHorizontal: spacing[4],
    paddingTop: spacing[6],
  },
  inner: {
    width: "100%",
    maxWidth: 480,
    alignSelf: "center",
  },
  modes: {
    flexDirection: "row",
    gap: spacing[6],
    marginBottom: spacing[6],
    borderBottomWidth: sizes.borderThin,
    borderBottomColor: colors.glassBorder,
  },
  mode: {
    justifyContent: "center",
    minHeight: sizes.buttonMd,
    borderBottomWidth: sizes.focusOutline,
    borderBottomColor: colors.transparent,
  },
  modeActive: {
    borderBottomColor: colors.lime500,
  },
  modeText: {
    color: colors.textSecondary,
    fontSize: fontSize.sm,
    fontFamily: fontFamily.semibold,
    lineHeight: lineHeight(fontSize.sm, lineHeightRatio.normal),
  },
  modeTextActive: {
    color: colors.textPrimary,
  },
});
