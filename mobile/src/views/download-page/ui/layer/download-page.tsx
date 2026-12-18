import { ScrollView } from "react-native";

import { DownloadHero } from "@/widgets/download-hero";
import { DownloadPlatforms } from "@/widgets/download-platforms";

import { styles } from "../styles/download-page.styles";

export function DownloadPage() {
  return (
    <ScrollView
      contentContainerStyle={styles.content}
      showsVerticalScrollIndicator={false}
      style={styles.scroll}
    >
      <DownloadHero />
      <DownloadPlatforms />
    </ScrollView>
  );
}
