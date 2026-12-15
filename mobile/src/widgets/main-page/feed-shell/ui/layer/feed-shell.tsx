import { LinearGradient } from "expo-linear-gradient";
import type { PropsWithChildren } from "react";
import { View } from "react-native";

import { useFeedShell } from "../../hooks/use-feed-shell";

import { styles } from "../styles/feed-shell.styles";

export function FeedShell({ children }: PropsWithChildren) {
  const { palette } = useFeedShell();

  return (
    <View style={[styles.shell, { backgroundColor: palette.background }]}>
      <LinearGradient
        colors={[palette.ambient, "transparent"]}
        end={{ x: 0.5, y: 1 }}
        pointerEvents="none"
        start={{ x: 0.5, y: 0 }}
        style={styles.atmosphere}
      />

      {children}
    </View>
  );
}
