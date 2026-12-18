import { useEffect, useState } from "react";

import { AccessibilityInfo } from "react-native";

import { useThemeStore } from "./theme-store";

export function useAppReducedMotion() {
  const preference = useThemeStore((state) => state.reduceMotion);
  const [system, setSystem] = useState(false);

  useEffect(() => {
    let active = true;

    AccessibilityInfo.isReduceMotionEnabled().then((enabled) => {
      if (active) setSystem(enabled);
    });

    const subscription = AccessibilityInfo.addEventListener(
      "reduceMotionChanged",
      setSystem,
    );

    return () => {
      active = false;
      subscription.remove();
    };
  }, []);

  return preference || system;
}
