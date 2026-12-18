import { Text, View } from "react-native";

import { DevicePreview } from "./components/device-preview";

import { styles } from "../styles/download-hero.styles";

export function DownloadHero() {
  return (
    <View style={styles.hero}>
      <View style={styles.content}>
        <Text style={styles.title}>Veyra на любом экране</Text>
        <Text style={styles.description}>
          Смотри видео и Shorts на компьютере, телефоне или планшете.
        </Text>
      </View>
      <DevicePreview />
    </View>
  );
}
