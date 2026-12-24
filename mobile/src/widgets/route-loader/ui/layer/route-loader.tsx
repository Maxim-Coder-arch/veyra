import { LinearGradient } from "expo-linear-gradient";
import { useEffect, useRef, useState } from "react";
import {
  Animated,
  Easing,
  Text,
  useWindowDimensions,
} from "react-native";

import { motionDuration, motionEase } from "@/shared/config/motion";
import { useReducedMotion } from "@/shared/lib/use-reduced-motion";
import { useFeedPalette } from "@/shared/model/appearance";

import { useRouteLoader } from "../../hooks/use-route-loader";

import { LoaderLabel } from "./components/loader-label";
import { LoaderWave } from "./components/loader-wave";

import { styles } from "../styles/route-loader.styles";

export function RouteLoader() {
  const { visible, label } = useRouteLoader();
  const palette = useFeedPalette();
  const reducedMotion = useReducedMotion();
  const { height } = useWindowDimensions();

  const progress = useRef(new Animated.Value(0)).current;
  const [mounted, setMounted] = useState(false);

  useEffect(() => {
    if (visible) {
      setMounted(true);
      progress.setValue(0);

      Animated.timing(progress, {
        toValue: 1,
        duration: motionDuration.medium * 1000,
        easing: Easing.bezier(...motionEase.smooth),
        useNativeDriver: true,
      }).start();

      return;
    }

    Animated.timing(progress, {
      toValue: 2,
      duration: motionDuration.fast * 1000,
      easing: Easing.bezier(...motionEase.smooth),
      useNativeDriver: true,
    }).start(({ finished }) => {
      if (finished) setMounted(false);
    });
  }, [progress, visible]);

  const translateY = progress.interpolate({
    inputRange: [0, 1, 2],
    outputRange: [height, 0, -height],
  });

  return (
    <>
      <Text accessibilityLiveRegion="polite" style={styles.announcer}>
        {visible ? `Загрузка: ${label}` : ""}
      </Text>

      {mounted && (
        <Animated.View
          accessibilityElementsHidden
          importantForAccessibility="no-hide-descendants"
          pointerEvents="none"
          style={[
            styles.overlay,
            {
              backgroundColor: palette.background,
              transform: [{ translateY }],
            },
          ]}
        >
          <LinearGradient
            colors={["transparent", palette.accent, "transparent"]}
            end={{ x: 1, y: 0 }}
            start={{ x: 0, y: 0 }}
            style={styles.edge}
          />

          <LoaderWave color={palette.accent} reducedMotion={reducedMotion} />

          <LoaderLabel label={label} />
        </Animated.View>
      )}
    </>
  );
}
