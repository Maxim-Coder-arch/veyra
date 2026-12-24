import { useEffect, useRef } from "react";
import { Animated, Easing, View } from "react-native";

import { motionEase } from "@/shared/config/motion";

import { loaderBars, loaderWave } from "../../../models/loader.data";
import type { LoaderBar } from "../../../models/types";

import { styles } from "../../styles/route-loader.styles";

function WaveBar({
  bar,
  color,
  reducedMotion,
}: {
  bar: LoaderBar;
  color: string;
  reducedMotion: boolean;
}) {
  const scaleY = useRef(new Animated.Value(loaderWave.restScale)).current;

  useEffect(() => {
    if (reducedMotion) {
      scaleY.setValue(bar.peak);
      return;
    }

    const halfCycle = (loaderWave.cycle * 1000) / 2;

    const animation = Animated.loop(
      Animated.sequence([
        Animated.delay(bar.delay * 1000),
        Animated.timing(scaleY, {
          toValue: bar.peak,
          duration: halfCycle,
          easing: Easing.bezier(...motionEase.inOut),
          useNativeDriver: true,
        }),
        Animated.timing(scaleY, {
          toValue: loaderWave.restScale,
          duration: halfCycle,
          easing: Easing.bezier(...motionEase.inOut),
          useNativeDriver: true,
        }),
      ]),
    );

    animation.start();

    return () => animation.stop();
  }, [bar.delay, bar.peak, reducedMotion, scaleY]);

  return (
    <Animated.View
      style={[
        styles.bar,
        {
          backgroundColor: color,
          opacity: bar.opacity,
          transform: [{ scaleY }],
        },
      ]}
    />
  );
}

export function LoaderWave({
  color,
  reducedMotion,
}: {
  color: string;
  reducedMotion: boolean;
}) {
  return (
    <View style={styles.wave}>
      {loaderBars.map((bar) => (
        <WaveBar
          bar={bar}
          color={color}
          key={bar.id}
          reducedMotion={reducedMotion}
        />
      ))}
    </View>
  );
}
