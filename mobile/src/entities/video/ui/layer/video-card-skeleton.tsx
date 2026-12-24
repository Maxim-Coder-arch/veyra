import { View } from "react-native";

import { Skeleton } from "@/shared/ui/skeleton";

import { styles } from "../styles/video-card-skeleton.styles";

export function VideoCardSkeleton() {
  return (
    <View accessible={false} style={styles.card}>
      <Skeleton style={styles.thumbnail} />
      <View style={styles.details}>
        <Skeleton style={styles.title} />
        <Skeleton style={styles.meta} />
      </View>
    </View>
  );
}
