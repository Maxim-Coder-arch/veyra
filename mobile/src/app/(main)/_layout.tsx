import { Slot } from "expo-router";
import { StyleSheet, View } from "react-native";

import { AppHeader } from "@/widgets/app-header";
import { FeedNavigation } from "@/widgets/app-navigation";
import { FeedShell } from "@/widgets/main-page/feed-shell";
import { RouteLoader } from "@/widgets/route-loader";

export default function MainLayout() {
  return (
    <FeedShell>
      <RouteLoader />
      <AppHeader />

      <View style={styles.content}>
        <Slot />
      </View>

      <FeedNavigation />

      <RouteLoader />
    </FeedShell>
  );
}

const styles = StyleSheet.create({
  content: {
    flex: 1,
  },
});
