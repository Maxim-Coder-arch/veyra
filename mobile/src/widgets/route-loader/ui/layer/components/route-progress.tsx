import { useEffect, useRef } from "react";
import { Animated, Easing, View } from "react-native";

import { useAppReducedMotion, useFeedPalette, } from "@/shared/model/appearance";

import { useRouteLoader } from "../../../hooks/use-route-loader";

import { styles } from "../../styles/route-loader.styles";

export function RouteProgress() {
  const visible = useRouteLoader();
  const reducedMotion = useAppReducedMotion();
  const palette = useFeedPalette();
  const progress = useRef(new Animated.Value(0)).current;

  useEffect(() => {
    if (!visible) {
      progress.setValue(0);
      return;
    }

    if (reducedMotion) {
      progress.setValue(1);
      return;
    }

    progress.setValue(0);
    const animation = Animated.timing(progress, {
      toValue: 1,
      duration: 600,
      easing: Easing.out(Easing.quad),
      useNativeDriver: false,
    });

    animation.start();

    return () => animation.stop();
  }, [progress, reducedMotion, visible]);

  if (!visible) return null;

  return (
    <View pointerEvents="none" style={styles.track}>
      <Animated.View
        style={[
          styles.line,
          {
            backgroundColor: palette.accent,
            width: progress.interpolate({
              inputRange: [0, 1],
              outputRange: ["0%", "100%"],
            }),
          },
        ]}
      />
    </View>
  );
}
