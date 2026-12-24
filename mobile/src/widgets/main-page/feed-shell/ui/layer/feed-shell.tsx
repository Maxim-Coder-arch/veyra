import type { PropsWithChildren } from "react";
import { View } from "react-native";

import { useFeedShell } from "../../hooks/use-feed-shell";

import { FeedAtmosphere } from "./components/feed-atmosphere";

import { styles } from "../styles/feed-shell.styles";

export function FeedShell({ children }: PropsWithChildren) {
  const { palette } = useFeedShell();

  return (
    <View style={[styles.shell, { backgroundColor: palette.background }]}>
      <FeedAtmosphere />

      {children}
    </View>
  );
}
