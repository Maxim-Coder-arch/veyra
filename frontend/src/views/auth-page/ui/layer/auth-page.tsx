"use client";

import { useRouter } from "next/navigation";
import { useEffect } from "react";

import { useAuthStore } from "@/shared/model/auth";
import { AuthForm, type AuthMode } from "@/widgets/auth-form";

import styles from "../styles/auth-page.module.scss";

export function AuthPage({ mode }: { mode: AuthMode }) {
  const isLogin = mode === "login";
  const router = useRouter();
  const status = useAuthStore((state) => state.status);

  useEffect(() => {
    if (status === "authenticated") {
      router.replace("/");
    }
  }, [router, status]);

  return (
    <section aria-labelledby="auth-title" className={styles.page}>
      <header className={styles.heading}>
        <h1 id="auth-title">{isLogin ? "Войти в Veyra" : "Создать аккаунт"}</h1>
        <p>{isLogin ? "Продолжи смотреть с того места, где остановился." : "Сохраняй видео и следи за любимыми авторами."}</p>
      </header>
      {status === "loading" ? (
        <p aria-live="polite" className={styles.loading} role="status">
          Проверяем сессию…
        </p>
      ) : (
        <AuthForm mode={mode} />
      )}
    </section>
  );
}
