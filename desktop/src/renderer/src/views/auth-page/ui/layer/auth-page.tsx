import { useEffect } from "react";
import { useNavigate } from "react-router-dom";

import { useCurrentUser } from "@/shared/model/auth";
import { AuthForm, type AuthMode } from "@/widgets/auth-form";

import styles from "../styles/auth-page.module.scss";

export const AuthPage = ({ mode }: { mode: AuthMode }) => {
  const isLogin = mode === "login";
  const navigate = useNavigate();
  const { data: user, isPending } = useCurrentUser();

  useEffect(() => {
    if (user) {
      navigate("/", { replace: true });
    }
  }, [navigate, user]);

  return (
    <section aria-labelledby="auth-title" className={styles.page}>
      <header className={styles.heading}>
        <h1 id="auth-title">{isLogin ? "Войти в Veyra" : "Создать аккаунт"}</h1>
        <p>
          {isLogin
            ? "Продолжи смотреть с того места, где остановился."
            : "Сохраняй видео и следи за любимыми авторами."}
        </p>
      </header>
      {isPending ? (
        <p aria-live="polite" className={styles.loading} role="status">
          Проверяем сессию…
        </p>
      ) : (
        <AuthForm mode={mode} />
      )}
    </section>
  );
};
