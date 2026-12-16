import { useRouter } from "next/navigation";
import { useState, type ChangeEvent, type FormEvent } from "react";

import { ApiError } from "@/shared/api/http";
import { useAuthStore } from "@/shared/model/auth";

import type { AuthFormValues, AuthMode } from "../model/types";

const initialValues: AuthFormValues = {
  userName: "",
  displayName: "",
  email: "",
  password: "",
  confirmation: "",
};

export function useAuthForm(mode: AuthMode) {
  const router = useRouter();
  const login = useAuthStore((state) => state.login);
  const register = useAuthStore((state) => state.register);

  const [values, setValues] = useState<AuthFormValues>(initialValues);
  const [error, setError] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  function updateValue(event: ChangeEvent<HTMLInputElement>) {
    const { name, value } = event.target;
    setValues((current) => ({ ...current, [name]: value }));

    if (error) setError(null);
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    if (isSubmitting) return;

    const email = values.email.trim();
    const password = values.password;

    if (!email || !password) {
      setError("Заполните почту и пароль.");
      return;
    }

    if (mode === "register") {
      const userName = values.userName.trim();

      if (userName.length < 3 || userName.length > 30) {
        setError("Имя пользователя должно содержать от 3 до 30 символов.");
        return;
      }

      if (values.displayName.trim().length > 50) {
        setError("Отображаемое имя должно содержать не более 50 символов.");
        return;
      }

      if (password.length < 15 || password.length > 128) {
        setError("Пароль должен содержать от 15 до 128 символов.");
        return;
      }

      if (!/\p{L}/u.test(password) || !/\d/.test(password)) {
        setError("Пароль должен содержать буквы и цифры.");
        return;
      }

      if (password !== values.confirmation) {
        setError("Пароли не совпадают.");
        return;
      }
    }

    setError(null);
    setIsSubmitting(true);

    try {
      if (mode === "login") {
        await login({ email, password });
      } else {
        await register({
          userName: values.userName.trim(),
          email,
          password,
          displayName: values.displayName.trim() || undefined,
        });
      }

      router.replace("/");
    } catch (caught) {
      setError(
        caught instanceof ApiError
          ? caught.message
          : "Не удалось выполнить запрос. Проверьте подключение и попробуйте снова.",
      );
    } finally {
      setIsSubmitting(false);
    }
  }

  return { values, error, isSubmitting, updateValue, handleSubmit };
}
