import { AuthForm, type AuthMode } from "@/widgets/auth-form";

import styles from "../styles/auth-page.module.scss";

export function AuthPage({ mode }: { mode: AuthMode }) {
  const isLogin = mode === "login";

  return (
    <section aria-labelledby="auth-title" className={styles.page}>
      <header className={styles.heading}>
        <h1 id="auth-title">{isLogin ? "Войти в Veyra" : "Создать аккаунт"}</h1>
        <p>{isLogin ? "Продолжи смотреть с того места, где остановился." : "Сохраняй видео и следи за любимыми авторами."}</p>
      </header>
      <AuthForm mode={mode} />
    </section>
  );
}
