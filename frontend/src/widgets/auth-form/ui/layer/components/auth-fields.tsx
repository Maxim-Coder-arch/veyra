import type { AuthMethod, AuthMode } from "../../../model/types";
import { AuthField } from "./auth-field";

export function AuthFields({ mode, method }: { mode: AuthMode; method: AuthMethod }) {
  const isRegister = mode === "register";

  return (
    <>
      {isRegister && <AuthField autoComplete="username" label="Имя пользователя" name="username" required />}
      {method === "sms" ? (
        <AuthField autoComplete="tel" label="Номер телефона" name="phone" placeholder="+7 999 000-00-00" required type="tel" />
      ) : (
        <AuthField autoComplete="email" label="Электронная почта" name="email" placeholder="name@example.com" required type="email" />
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
