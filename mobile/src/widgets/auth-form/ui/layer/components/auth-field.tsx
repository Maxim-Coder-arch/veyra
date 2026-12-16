import { Eye, EyeOff } from "lucide-react-native";
import { useState } from "react";
import { Pressable, Text, TextInput, View, type TextInputProps } from "react-native";

import { colors, sizes } from "@/shared/config/theme";

import { styles } from "../../styles/auth-form.styles";

interface AuthFieldProps extends Omit<TextInputProps, "style"> {
  label: string;
  hint?: string;
  password?: boolean;
}

export function AuthField({ label, hint, password, editable = true, ...props }: AuthFieldProps) {
  const [visible, setVisible] = useState(false);
  const VisibilityIcon = visible ? EyeOff : Eye;

  return (
    <View style={styles.field}>
      <Text style={styles.label}>{label}</Text>

      <View style={styles.inputWrap}>
        <TextInput
          accessibilityLabel={label}
          autoCapitalize="none"
          editable={editable}
          placeholderTextColor={colors.textTertiary}
          secureTextEntry={password && !visible}
          style={[
            styles.input,
            password && styles.inputReveal,
            !editable && styles.inputDisabled,
          ]}
          {...props}
        />

        {password && (
          <Pressable
            accessibilityLabel={visible ? `Скрыть: ${label.toLowerCase()}` : `Показать: ${label.toLowerCase()}`}
            accessibilityRole="button"
            onPress={() => setVisible((current) => !current)}
            style={styles.reveal}
          >
            <VisibilityIcon color={colors.textSecondary} size={sizes.iconMd} />
          </Pressable>
        )}
      </View>

      {hint && <Text style={styles.hint}>{hint}</Text>}
    </View>
  );
}
