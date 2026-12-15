import { ScrollView, Text, View } from "react-native";

import type { TrendingAuthorsProps } from "../../model/types";

import { TrendingAuthorCard } from "./components/trending-author-card";

import { styles } from "../styles/trending-authors.styles";

export function TrendingAuthors({ creators }: TrendingAuthorsProps) {
  return (
    <View style={styles.section}>
      <View style={styles.heading}>
        <Text style={styles.title}>Авторы в тренде</Text>

        <Text style={styles.description}>
          Каналы, чьи работы чаще всего попадают в подборки этой недели.
        </Text>
      </View>

      <ScrollView
        contentContainerStyle={styles.listContent}
        horizontal
        showsHorizontalScrollIndicator={false}
      >
        {creators.map((creator) => (
          <TrendingAuthorCard creator={creator} key={creator.id} />
        ))}
      </ScrollView>
    </View>
  );
}
