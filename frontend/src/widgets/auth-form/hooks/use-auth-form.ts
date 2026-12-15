import { useState, type FormEvent } from "react";

import type { AuthMethod, AuthMode, AuthProvider } from "../model/types";

export function useAuthForm(mode: AuthMode) {
  const [method, setMethod] = useState<AuthMethod>("password");
  const [step, setStep] = useState<"credentials" | "code">("credentials");
  const [notice, setNotice] = useState<string | null>(null);

  function selectMethod(nextMethod: AuthMethod) {
    if (method === nextMethod) return;
    setStep("credentials");
    setNotice(null);
    setMethod(nextMethod);
  }

  function editContact() {
    setStep("credentials");
    setNotice(null);
  }

  function previewProvider(provider: AuthProvider) {
    setNotice(`Продолжение через ${provider} пока недоступно.`);
  }

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    if (method === "password") {
      setNotice(mode === "login" ? "Вход пока недоступен." : "Регистрация пока недоступна.");
      return;
    }

    if (step === "credentials") {
      setStep("code");
      setNotice("Это предпросмотр. Код не отправлен.");
      return;
    }

    setNotice("Подтверждение кода пока недоступно.");
  }

  return { method, step, notice, selectMethod, editContact, previewProvider, handleSubmit };
}
