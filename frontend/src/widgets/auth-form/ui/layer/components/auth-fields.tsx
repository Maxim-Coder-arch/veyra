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
      {isRegister && <AuthField autoComplete="username" label="Имя пользователя" name="username" required />}
      {method === "sms" ? (
        <AuthField
          autoComplete="tel"
          label="Номер телефона"
          name="phone"
          onChange={(event) => onPhoneChange(event.target.value)}
          placeholder="+7 999 000-00-00"
          required
          type="tel"
          value={phone}
        />
      ) : (
        <AuthField
          autoComplete="email"
          label="Электронная почта"
          name="email"
          onChange={(event) => onEmailChange(event.target.value)}
          placeholder="name@example.com"
          required
          type="email"
          value={email}
        />
      )}
      {method === "password" && (
        <>
          <AuthField
            autoComplete={isRegister ? "new-password" : "current-password"}
            hint={isRegister ? "Минимум 8 символов" : undefined}
            label="Пароль"
            minLength={isRegister ? 8 : undefined}
            name="password"
            required
            type="password"
          />
          {isRegister && <AuthField autoComplete="new-password" label="Повторите пароль" name="confirmation" required type="password" />}
        </>
      )}
    </>
  );
}
