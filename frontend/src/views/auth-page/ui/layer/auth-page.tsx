"use client";

import Link from "next/link";

import { Eye, EyeOff } from "lucide-react";

import { useId, useState, type FormEvent } from "react";

import styles from "../styles/auth-page.module.scss";

type AuthMode = "login" | "register";

export function AuthPage({ mode }: { mode: AuthMode }) {
    const isLogin = mode === "login";

    const usernameId = useId();
    const emailId = useId();
    const passwordId = useId();
    const confirmId = useId();

    const [username, setUsername] = useState("");
    const [email, setEmail] = useState("");
    const [password, setPassword] = useState("");
    const [confirmPassword, setConfirmPassword] = useState("");
    const [showPassword, setShowPassword] = useState(false);
    const [error, setError] = useState<string | null>(null);
    const [status, setStatus] = useState<string | null>(null);

    const handleSubmit = (event: FormEvent<HTMLFormElement>) => {
        event.preventDefault();

        setError(null);
        setStatus(null);

        const normalizedEmail = email.trim();

        if (!normalizedEmail || !password) {
            setError("Заполните email и пароль.");
            return;
        }

        if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(normalizedEmail)) {
            setError("Введите корректный email.");
            return;
        }

        if (!isLogin) {
            if (!username.trim()) {
                setError("Введите имя пользователя.");
                return;
            }

            if (password["length"] < 8) {
                setError("Пароль должен быть не короче 8 символов.");
                return;
            }

            if (password !== confirmPassword) {
                setError("Пароли не совпадают.");
                return;
            }
        }
    };

    return (
        <section className={styles["page"]} aria-labelledby="auth-title">
            <div className={styles["card"]}>
                <header className={styles["header"]}>
                    <p className={styles["kicker"]}>veyra</p>

                    <h1 className={styles["title"]} id="auth-title">
                        {isLogin ? "Вход" : "Регистрация"}
                    </h1>

                    <p className={styles["description"]}>
                        {isLogin
                            ? "Войдите, чтобы продолжить пользоваться платформой."
                            : "Создайте аккаунт, чтобы сохранять подписки и историю."}
                    </p>
                </header>

                <form className={styles["form"]} onSubmit={handleSubmit} noValidate>
                    {!isLogin && (
                        <div className={styles["field"]}>
                            <label htmlFor={usernameId}>Имя пользователя</label>

                            <input
                                autoComplete="username"
                                className={styles["input"]}
                                id={usernameId}
                                name="username"
                                onChange={(event) => setUsername(event.target.value)}
                                placeholder="Введите имя пользователя"
                                type="text"
                                value={username}
                            />
                        </div>
                    )}

                    <div className={styles["field"]}>
                        <label htmlFor={emailId}>Email</label>

                        <input
                            autoComplete="email"
                            className={styles["input"]}
                            id={emailId}
                            name="email"
                            onChange={(event) => setEmail(event.target.value)}
                            placeholder="name@example.com"
                            type="email"
                            value={email}
                        />
                    </div>

                    <div className={styles["field"]}>
                        <label htmlFor={passwordId}>Пароль</label>

                        <div className={styles["password"]}>
                            <input
                                autoComplete={isLogin ? "current-password" : "new-password"}
                                className={styles["input"]}
                                id={passwordId}
                                name="password"
                                onChange={(event) => setPassword(event.target.value)}
                                placeholder="Введите пароль"
                                type={showPassword ? "text" : "password"}
                                value={password}
                            />

                            <button
                                aria-label={
                                    showPassword ? "Скрыть пароль" : "Показать пароль"
                                }
                                className={styles["reveal"]}
                                onClick={() => setShowPassword((current) => !current)}
                                type="button"
                            >
                                {showPassword ? (
                                    <EyeOff aria-hidden="true" />
                                ) : (
                                    <Eye aria-hidden="true" />
                                )}
                            </button>
                        </div>
                    </div>

                    {!isLogin && (
                        <div className={styles["field"]}>
                            <label htmlFor={confirmId}>Повторите пароль</label>

                            <input
                                autoComplete="new-password"
                                className={styles["input"]}
                                id={confirmId}
                                name="confirmPassword"
                                onChange={(event) => setConfirmPassword(event.target.value)}
                                placeholder="Повторите пароль"
                                type={showPassword ? "text" : "password"}
                                value={confirmPassword}
                            />
                        </div>
                    )}

                    {error && (
                        <p className={styles["error"]} role="alert">
                            {error}
                        </p>
                    )}

                    {status && (
                        <p className={styles["status"]} role="status">
                            {status}
                        </p>
                    )}

                    <button className={styles["submit"]} type="submit">
                        {isLogin ? "Войти" : "Зарегистрироваться"}
                    </button>
                </form>

                <p className={styles["switch"]}>
                    {isLogin ? "Нет аккаунта?" : "Уже есть аккаунт?"}{" "}
                    <Link
                        className={styles["link"]}
                        href={isLogin ? "/auth/register" : "/auth/login"}
                    >
                        {isLogin ? "Зарегистрироваться" : "Войти"}
                    </Link>
                </p>
            </div>
        </section>
    );
}