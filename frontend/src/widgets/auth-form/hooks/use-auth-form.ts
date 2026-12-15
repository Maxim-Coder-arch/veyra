import { useState, type FormEvent } from "react";

import type { AuthMethod, AuthMode, AuthProvider } from "../model/types";

export function useAuthForm(mode: AuthMode) {
  const [method, setMethod] = useState<AuthMethod>("password");
  const [step, setStep] = useState<"credentials" | "code">("credentials");
  const [email, setEmail] = useState("");
  const [phone, setPhone] = useState("");
  const [notice, setNotice] = useState<{ target: "form" | "provider"; text: string } | null>(null);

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
    setNotice({ target: "provider", text: `Продолжение через ${provider} пока недоступно.` });
  }

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    if (method === "password") {
      setNotice({ target: "form", text: mode === "login" ? "Вход пока недоступен." : "Регистрация пока недоступна." });
      return;
    }

    if (step === "credentials") {
      setStep("code");
      setNotice({ target: "form", text: "Это предпросмотр. Код не отправлен." });
      return;
    }

    setNotice({ target: "form", text: "Подтверждение кода пока недоступно." });
  }

  return { method, step, email, phone, notice, selectMethod, editContact, previewProvider, handleSubmit, setEmail, setPhone };
}
