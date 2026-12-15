import { Pause, Play } from "lucide-react-native";
import { Pressable, View } from "react-native";

import { colors, sizes } from "@/shared/config/theme";

import { useFeedMarquee } from "../../hooks/use-feed-maquee";

import { MarqueeTrack } from "./components/marquee-track";

import { styles } from "../styles/feed-marquee.styles";

export function FeedMarquee() {
  const { paused, toggle } = useFeedMarquee();

  return (
    <View style={styles.marquee}>
      <MarqueeTrack paused={paused} />

      <Pressable
        accessibilityLabel={
          paused
            ? "Продолжить бегущую строку"
            : "Остановить бегущую строку"
        }
        accessibilityRole="button"
        onPress={toggle}
        style={styles.pause}
      >
        {paused ? (
          <Play color={colors.textPrimary} size={sizes.iconSm} />
        ) : (
          <Pause color={colors.textPrimary} size={sizes.iconSm} />
        )}
      </Pressable>
    </View>
  );
}
