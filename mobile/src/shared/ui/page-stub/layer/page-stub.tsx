import { Text, View } from "react-native";

import { styles } from "../styles/page-stub.styles";

export function PageStub({ title }: { title: string }) {
  return (
    <View style={styles.page}>
      <Text style={styles.title}>{title}</Text>
    </View>
  );
}
