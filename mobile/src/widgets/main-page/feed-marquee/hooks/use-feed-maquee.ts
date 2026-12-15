import { useState } from "react";

export function useFeedMarquee() {
  const [paused, setPaused] = useState(false);

  const toggle = () => {
    setPaused((current) => !current);
  };

  return { paused, toggle };
}
