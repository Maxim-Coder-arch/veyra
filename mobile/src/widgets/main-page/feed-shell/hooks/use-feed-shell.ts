import { useFeedPalette, useThemeStore } from "@/shared/model/appearance";

export function useFeedShell() {
  const theme = useThemeStore((state) => state.theme);
  const palette = useFeedPalette();

  return { theme, palette };
}
