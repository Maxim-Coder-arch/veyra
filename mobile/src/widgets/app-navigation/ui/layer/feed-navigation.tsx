import { View } from "react-native";
import { useSafeAreaInsets } from "react-native-safe-area-context";

import { spacing } from "@/shared/config/theme";
import { useFeedPalette } from "@/shared/model/appearance";

import { useFeedNavigation } from "../../hooks/use-feed-navigation";

import { NavigationItem } from "./components/navigation-item";

import { styles } from "../styles/feed-navigation.styles";

export function FeedNavigation() {
  const insets = useSafeAreaInsets();
  const palette = useFeedPalette();
  const { active, destinations, handleNavigation } = useFeedNavigation();

  return (
    <View
      accessibilityRole="tablist"
      style={[
        styles.bar,
        {
          backgroundColor: palette.navigation,
          paddingBottom: insets.bottom + spacing[1],
        },
      ]}
    >
      {destinations.map((destination) => (
        <NavigationItem
          active={active === destination.id}
          destination={destination}
          key={destination.id}
          onPress={() => handleNavigation(destination)}
        />
      ))}
    </View>
  );
}
