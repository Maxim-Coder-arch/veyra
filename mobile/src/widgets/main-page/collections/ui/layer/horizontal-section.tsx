import { ScrollView, Text, View } from "react-native";

import type { HorizontalSectionProps } from "../../model/types";

import { styles } from "../styles/horizontal-section.styles";

export function HorizontalSection({
  children,
  title,
  description,
}: HorizontalSectionProps) {
  return (
    <View style={styles.section}>
      <View style={styles.heading}>
        <Text style={styles.title}>{title}</Text>

        {description && <Text style={styles.description}>{description}</Text>}
      </View>

      <ScrollView
        contentContainerStyle={styles.row}
        horizontal
        showsHorizontalScrollIndicator={false}
      >
        {children}
      </ScrollView>
    </View>
  );
}
