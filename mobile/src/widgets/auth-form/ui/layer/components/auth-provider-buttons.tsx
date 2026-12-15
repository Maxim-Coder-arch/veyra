import { Pressable, Text, View } from "react-native";

import { authProviders } from "../../../model/methods.data";
import type { AuthProvider } from "../../../model/types";

import { styles } from "../../styles/auth-form.styles";

export function AuthProviderButtons({ onSelect }: { onSelect: (provider: AuthProvider) => void }) {
  return (
    <View accessibilityLabel="Сторонние сервисы" style={styles.external}>
      <View style={styles.separator}>
        <View style={styles.separatorLine} />
        <Text style={styles.separatorText}>Или продолжить через</Text>
        <View style={styles.separatorLine} />
      </View>

      <View style={styles.providers}>
        {authProviders.map((provider) => (
          <Pressable
            accessibilityLabel={`Продолжить через ${provider}`}
            accessibilityRole="button"
            key={provider}
            onPress={() => onSelect(provider)}
            style={styles.provider}
          >
            <Text style={styles.providerText}>{provider}</Text>
          </Pressable>
        ))}
      </View>
    </View>
  );
}
