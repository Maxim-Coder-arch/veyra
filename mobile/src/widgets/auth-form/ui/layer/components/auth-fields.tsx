import type { AuthFormValues, AuthMode } from "../../../model/types";
import { AuthField } from "./auth-field";

interface AuthFieldsProps {
  mode: AuthMode;
  values: AuthFormValues;
  disabled: boolean;
  onChange: (name: keyof AuthFormValues, value: string) => void;
}

export function AuthFields({ mode, values, disabled, onChange }: AuthFieldsProps) {
  const isRegister = mode === "register";

  return (
    <>
      {isRegister && (
        <AuthField
          editable={!disabled}
          hint="От 3 до 30 символов"
          label="Имя пользователя"
          maxLength={30}
          onChangeText={(value) => onChange("userName", value)}
          placeholder="username"
          textContentType="username"
          value={values.userName}
        />
      )}

      {isRegister && (
        <AuthField
          editable={!disabled}
          label="Отображаемое имя"
          maxLength={50}
          onChangeText={(value) => onChange("displayName", value)}
          placeholder="Как вас показывать"
          textContentType="name"
          value={values.displayName}
        />
      )}

      <AuthField
        autoCapitalize="none"
        editable={!disabled}
        keyboardType="email-address"
        label="Электронная почта"
        onChangeText={(value) => onChange("email", value)}
        placeholder="name@example.com"
        textContentType="emailAddress"
        value={values.email}
      />

      <AuthField
        editable={!disabled}
        hint={isRegister ? "От 15 символов, буквы и цифры" : undefined}
        label="Пароль"
        maxLength={128}
        onChangeText={(value) => onChange("password", value)}
        password
        textContentType={isRegister ? "newPassword" : "password"}
        value={values.password}
      />

      {isRegister && (
        <AuthField
          editable={!disabled}
          label="Повторите пароль"
          maxLength={128}
          onChangeText={(value) => onChange("confirmation", value)}
          password
          textContentType="newPassword"
          value={values.confirmation}
        />
      )}
    </>
  );
}
