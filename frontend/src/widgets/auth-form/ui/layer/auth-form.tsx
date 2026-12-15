"use client";

import { AnimatePresence, motion, useReducedMotion } from "framer-motion";
import { ArrowLeft, ArrowRight } from "lucide-react";

import { motionDuration, motionEase, motionOffset } from "@/shared/config/motion";

import { useAuthForm } from "../../hooks/use-auth-form";
import type { AuthMode } from "../../model/types";
import { AuthField } from "./components/auth-field";
import { AuthFields } from "./components/auth-fields";
import { AuthMethodPicker } from "./components/auth-method-picker";
import { AuthProviderButtons } from "./components/auth-provider-buttons";

import styles from "../styles/auth-form.module.scss";

export function AuthForm({ mode }: { mode: AuthMode }) {
  const { method, step, notice, selectMethod, editContact, previewProvider, handleSubmit } = useAuthForm(mode);
  const reducedMotion = useReducedMotion();
  const isCodeStep = step === "code";
  const transition = { duration: reducedMotion ? 0 : motionDuration.fast, ease: motionEase.smooth };
  const submitLabel = isCodeStep
    ? "Подтвердить код"
    : method !== "password" ? "Получить код" : mode === "login" ? "Войти" : "Создать аккаунт";

  return (
    <motion.div className={styles.access} layout={reducedMotion ? false : "size"} transition={transition}>
      <AuthMethodPicker method={method} onChange={selectMethod} />
      <form className={styles.form} onSubmit={handleSubmit}>
        <AnimatePresence initial={false} mode="wait">
          <motion.div
            animate={{ opacity: 1, y: 0 }}
            className={styles.fields}
            exit={reducedMotion ? undefined : { opacity: 0, y: -motionOffset.sm }}
            initial={reducedMotion ? false : { opacity: 0, y: motionOffset.sm }}
            key={`${method}-${step}`}
            transition={transition}
          >
            {isCodeStep ? (
              <>
                <AuthField autoComplete="one-time-code" inputMode="numeric" label="Код подтверждения" maxLength={6} name="code" pattern="[0-9]{6}" required />
                <button className={styles.edit} onClick={editContact} type="button">
                  <ArrowLeft aria-hidden="true" /> {method === "sms" ? "Изменить номер" : "Изменить почту"}
                </button>
              </>
            ) : <AuthFields method={method} mode={mode} />}
          </motion.div>
        </AnimatePresence>
        <motion.button className={styles.submit} type="submit" whileTap={reducedMotion ? undefined : { scale: 0.98 }}>
          {submitLabel} <ArrowRight aria-hidden="true" />
        </motion.button>
      </form>
      <AuthProviderButtons onSelect={previewProvider} />
      <div aria-live="polite" className={styles.noticeArea} role="status">
        {notice && <p>{notice}</p>}
      </div>
    </motion.div>
  );
}
