import { Text, View } from "react-native";

import { platformGroups } from "../../model/platforms.data";
import { PlatformCard } from "./components/platform-card";

import { styles } from "../styles/download-platforms.styles";

export function DownloadPlatforms() {
  return (
    <View style={styles.section}>
      <Text style={styles.title}>Выбери платформу</Text>

      <View style={styles.groups}>
        {platformGroups.map(({ id, title, platforms }) => (
          <View key={id} style={styles.group}>
            <Text style={styles.groupTitle}>{title}</Text>
            <View style={styles.cards}>
              {platforms.map((platform) => (
                <PlatformCard
                  key={platform.name}
                  {...platform}
                />
              ))}
            </View>
          </View>
        ))}
      </View>
    </View>
  );
}
