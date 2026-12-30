import { useEffect, useRef, useState } from "react";

// Delay supplemental requests until their group is close to the visible area.
export function useNearby() {
  const ref = useRef<HTMLDivElement>(null);
  const [nearby, setNearby] = useState(false);

  useEffect(() => {
    if (!ref.current || typeof IntersectionObserver === "undefined") {
      setNearby(true);
      return;
    }
    const observer = new IntersectionObserver(([entry]) => {
      if (entry.isIntersecting) {
        setNearby(true);
        observer.disconnect();
      }
    }, { rootMargin: "400px 0px" });
    observer.observe(ref.current);
    return () => observer.disconnect();
  }, []);

  return { ref, nearby };
}
