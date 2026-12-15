import { View } from "react-native";
import { useSafeAreaInsets } from "react-native-safe-area-context";

import { spacing } from "@/shared/config/theme";

import { HeaderActions } from "./components/header-actions";
import { HeaderBrand } from "./components/header-brand";

import { styles } from "../styles/app-header.styles";

export function AppHeader() {
  const insets = useSafeAreaInsets();

  return (
    <View style={[styles.header, { paddingTop: insets.top + spacing[2] }]}>
      <HeaderBrand />
      <HeaderActions />
    </View>
  );
}
