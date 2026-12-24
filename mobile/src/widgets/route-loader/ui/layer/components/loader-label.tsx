import { Text } from "react-native";

import { styles } from "../../styles/route-loader.styles";

export function LoaderLabel({ label }: { label: string }) {
  return <Text style={styles.label}>{label}</Text>;
}
