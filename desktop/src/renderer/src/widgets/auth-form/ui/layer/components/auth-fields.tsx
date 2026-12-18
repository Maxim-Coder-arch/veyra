import type { ChangeEvent } from "react";

import type { AuthFormValues, AuthMode } from "../../../model/types";
import { AuthField } from "./auth-field";

interface AuthFieldsProps {
  mode: AuthMode;
  values: AuthFormValues;
  disabled: boolean;
  onChange: (event: ChangeEvent<HTMLInputElement>) => void;
}

export const AuthFields = ({ mode, values, disabled, onChange }: AuthFieldsProps) => {
  const isRegister = mode === "register";

  return (
    <>
      {isRegister && (
        <AuthField
          autoComplete="username"
          disabled={disabled}
          label="Имя пользователя"
          maxLength={30}
          minLength={3}
          name="userName"
          onChange={onChange}
          placeholder="username"
          required
          value={values.userName}
        />
      )}
      {isRegister && (
        <AuthField
          autoComplete="name"
          disabled={disabled}
          label="Отображаемое имя"
          maxLength={50}
          name="displayName"
          onChange={onChange}
          placeholder="Как вас показывать"
          value={values.displayName}
        />
      )}
      <AuthField
        autoComplete="email"
        disabled={disabled}
        label="Электронная почта"
        name="email"
        onChange={onChange}
        placeholder="name@example.com"
        required
        type="email"
        value={values.email}
      />
      <AuthField
        autoComplete={isRegister ? "new-password" : "current-password"}
        disabled={disabled}
        hint={isRegister ? "От 15 символов, буквы и цифры" : undefined}
        label="Пароль"
        maxLength={128}
        minLength={isRegister ? 15 : undefined}
        name="password"
        onChange={onChange}
        required
        type="password"
        value={values.password}
      />
      {isRegister && (
        <AuthField
          autoComplete="new-password"
          disabled={disabled}
          label="Повторите пароль"
          name="confirmation"
          onChange={onChange}
          required
          type="password"
          value={values.confirmation}
        />
      )}
    </>
  );
};
