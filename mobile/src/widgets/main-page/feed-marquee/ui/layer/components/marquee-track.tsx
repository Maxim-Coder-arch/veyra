import { Asterisk } from "lucide-react-native";
import { useEffect, useRef, useState } from "react";
import { Animated, Easing, Text, View } from "react-native";

import { sizes } from "@/shared/config/theme";
import { useFeedPalette } from "@/shared/model/appearance";

import { styles } from "../../styles/feed-marquee.styles";

const copies = [0, 1, 2, 3];
const marqueeDuration = 18000;

export function MarqueeTrack({ paused }: { paused: boolean }) {
  const palette = useFeedPalette();
  const translateX = useRef(new Animated.Value(0)).current;
  const [groupWidth, setGroupWidth] = useState(0);

  useEffect(() => {
    if (!groupWidth) return;

    translateX.setValue(0);

    if (paused) return;

    const animation = Animated.loop(
      Animated.timing(translateX, {
        toValue: -groupWidth,
        duration: marqueeDuration,
        easing: Easing.linear,
        useNativeDriver: true,
      }),
    );

    animation.start();

    return () => animation.stop();
  }, [groupWidth, paused, translateX]);

  const renderGroup = (key: string, measure?: boolean) => (
    <View
      key={key}
      onLayout={
        measure
          ? (event) => setGroupWidth(event.nativeEvent.layout.width)
          : undefined
      }
      style={styles.group}
    >
      {copies.map((copy) => (
        <View key={copy} style={styles.phrase}>
          <Text style={[styles.phraseText, { color: palette.accent }]}>
            Смотри шире
          </Text>
          <Asterisk color={palette.accent} size={sizes.iconXl} />
        </View>
      ))}
    </View>
  );

  return (
    <View style={styles.viewport}>
      <Animated.View style={[styles.track, { transform: [{ translateX }] }]}>
        {renderGroup("first", true)}
        {renderGroup("second")}
      </Animated.View>
    </View>
  );
}
