import { ScrollView, View, } from "react-native";

import { Skeleton } from "@/shared/ui/skeleton";

import { styles } from "../../styles/profile-page-skeleton.styles";

export function ProfilePageSkeleton() {
  return (
    <ScrollView
      accessible={false}
      contentContainerStyle={styles.content}
      showsVerticalScrollIndicator={false}
      style={styles.scroll}
    >
      <View style={styles.avatarRow}>
        <View style={styles.identity}>
          <Skeleton style={styles.avatar} />
          <View style={styles.identityText}>
            <Skeleton style={styles.label} />
            <Skeleton style={styles.name} />
            <Skeleton style={styles.hint} />
          </View>
        </View>
        <Skeleton style={styles.button} />
      </View>

      <View style={styles.card}>
        <Skeleton style={styles.heading} />
        <Skeleton style={styles.input} />
        <Skeleton style={styles.input} />
        <Skeleton style={styles.textarea} />
        <View style={styles.row}>
          <Skeleton style={styles.hint} />
          <Skeleton style={styles.button} />
        </View>
      </View>

      <View style={styles.card}>
        <Skeleton style={styles.heading} />
        <View style={styles.row}>
          <Skeleton style={styles.label} />
          <Skeleton style={styles.hint} />
        </View>
        <View style={styles.row}>
          <Skeleton style={styles.label} />
          <Skeleton style={styles.hint} />
        </View>
      </View>
    </ScrollView>
  );
}
