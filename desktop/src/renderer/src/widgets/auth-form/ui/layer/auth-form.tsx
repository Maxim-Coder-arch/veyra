import { motion, useReducedMotion } from "framer-motion";
import { ArrowRight } from "lucide-react";

import { Link } from "@/shared/ui/link";

import { motionDuration, motionEase, motionOffset } from "@/shared/config/motion";

import { useAuthForm } from "../../hooks/use-auth-form";
import type { AuthMode } from "../../model/types";
import { AuthFields } from "./components/auth-fields";

import styles from "../styles/auth-form.module.scss";

export const AuthForm = ({ mode }: { mode: AuthMode }) => {
  const { values, error, isSubmitting, updateValue, handleSubmit } = useAuthForm(mode);
  const reducedMotion = useReducedMotion();
  const isLogin = mode === "login";
  const transition = { duration: reducedMotion ? 0 : motionDuration.fast, ease: motionEase.smooth };
  const submitLabel = isSubmitting
    ? isLogin
      ? "Входим…"
      : "Создаём аккаунт…"
    : isLogin
      ? "Войти"
      : "Создать аккаунт";

  return (
    <motion.div className={styles.access} layout={reducedMotion ? false : "size"} transition={transition}>
      <form className={styles.form} onSubmit={handleSubmit}>
        <motion.div
          animate={{ opacity: 1, y: 0 }}
          className={styles.fields}
          initial={reducedMotion ? false : { opacity: 0, y: motionOffset.sm }}
          key={mode}
          transition={transition}
        >
          <AuthFields disabled={isSubmitting} mode={mode} onChange={updateValue} values={values} />
        </motion.div>
        <motion.button
          aria-busy={isSubmitting}
          className={styles.submit}
          disabled={isSubmitting}
          type="submit"
          whileTap={reducedMotion ? undefined : { scale: 0.98 }}
        >
          {submitLabel} <ArrowRight aria-hidden="true" />
        </motion.button>
        <div className={styles.noticeArea} role={error ? "alert" : "status"}>
          {error && <p className={styles.error}>{error}</p>}
        </div>
      </form>
      <p className={styles.switch}>
        {isLogin ? "Нет аккаунта?" : "Уже есть аккаунт?"}{" "}
        <Link href={isLogin ? "/auth/register" : "/auth/login"}>
          {isLogin ? "Зарегистрироваться" : "Войти"}
        </Link>
      </p>
    </motion.div>
  );
};
