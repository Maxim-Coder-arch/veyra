import { StyleSheet } from "react-native";

export const styles = StyleSheet.create({
  shell: {
    flex: 1,
  },
  atmospheres: {
    ...StyleSheet.absoluteFill,
  },
  layer: {
    ...StyleSheet.absoluteFill,
  },
  glow: {
    opacity: 0.12,
  },
  floor: {
    top: "50%",
  },
  content: {
    flex: 1,
  },
});
