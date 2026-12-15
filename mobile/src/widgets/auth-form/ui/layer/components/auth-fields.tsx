import type { AuthMethod, AuthMode } from "../../../model/types";
import { AuthField } from "./auth-field";

interface AuthFieldsProps {
  mode: AuthMode;
  method: AuthMethod;
  email: string;
  phone: string;
  onEmailChange: (email: string) => void;
  onPhoneChange: (phone: string) => void;
}

export function AuthFields({ mode, method, email, phone, onEmailChange, onPhoneChange }: AuthFieldsProps) {
  const isRegister = mode === "register";

  return (
    <>
      {isRegister && <AuthField label="Имя пользователя" textContentType="username" />}
      {method === "sms" ? (
        <AuthField
          keyboardType="phone-pad"
          label="Номер телефона"
          onChangeText={onPhoneChange}
          placeholder="+7 999 000-00-00"
          textContentType="telephoneNumber"
          value={phone}
        />
      ) : (
        <AuthField
          keyboardType="email-address"
          label="Электронная почта"
          onChangeText={onEmailChange}
          placeholder="name@example.com"
          textContentType="emailAddress"
          value={email}
        />
      )}
      {method === "password" && (
        <>
          <AuthField
            hint={isRegister ? "Минимум 8 символов" : undefined}
            label="Пароль"
            password
            textContentType={isRegister ? "newPassword" : "password"}
          />
          {isRegister && <AuthField label="Повторите пароль" password textContentType="newPassword" />}
        </>
      )}
    </>
  );
}
