import { Pressable, Text, View } from "react-native";

import { colors, sizes } from "@/shared/config/theme";

import { authMethods } from "../../../model/methods.data";
import type { AuthMethod } from "../../../model/types";

import { styles } from "../../styles/auth-form.styles";

export function AuthMethodPicker({ method, onChange }: { method: AuthMethod; onChange: (method: AuthMethod) => void }) {
  return (
    <View accessibilityLabel="Способ авторизации" style={styles.methods}>
      {authMethods.map(({ id, label, icon: Icon }) => {
        const isActive = method === id;

        return (
          <Pressable
            accessibilityRole="button"
            accessibilityState={{ selected: isActive }}
            key={id}
            onPress={() => onChange(id)}
            style={[styles.method, isActive && styles.methodActive]}
          >
            <Icon color={isActive ? colors.lime400 : colors.textSecondary} size={sizes.iconSm} />
            <Text style={[styles.methodText, isActive && styles.methodTextActive]}>{label}</Text>
          </Pressable>
        );
      })}
    </View>
  );
}
