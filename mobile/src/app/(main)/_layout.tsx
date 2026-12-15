import { Slot } from "expo-router";
import { StyleSheet, View } from "react-native";

import { AppHeader } from "@/widgets/app-header";
import { FeedNavigation } from "@/widgets/app-navigation";
import { FeedShell } from "@/widgets/main-page/feed-shell";

export default function MainLayout() {
  return (
    <FeedShell>
      <AppHeader />

      <View style={styles.content}>
        <Slot />
      </View>

      <FeedNavigation />
    </FeedShell>
  );
}

const styles = StyleSheet.create({
  content: {
    flex: 1,
  },
});
