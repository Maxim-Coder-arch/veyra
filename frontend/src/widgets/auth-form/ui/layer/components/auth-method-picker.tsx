import { motion, useReducedMotion } from "framer-motion";

import { motionDuration, motionEase } from "@/shared/config/motion";

import { authMethods } from "../../../model/methods.data";
import type { AuthMethod } from "../../../model/types";

import styles from "../../styles/auth-form.module.scss";

export function AuthMethodPicker({ method, onChange }: { method: AuthMethod; onChange: (method: AuthMethod) => void }) {
  const reducedMotion = useReducedMotion();

  return (
    <div aria-label="Способ авторизации" className={styles.methods} role="group">
      {authMethods.map(({ id, label, icon: Icon }) => (
        <button aria-pressed={method === id} className={styles.method} key={id} onClick={() => onChange(id)} type="button">
          {method === id && (
            <motion.span
              aria-hidden="true"
              className={styles.methodIndicator}
              layoutId="auth-method-indicator"
              transition={{ duration: reducedMotion ? 0 : motionDuration.fast, ease: motionEase.smooth }}
            />
          )}
          <Icon aria-hidden="true" />
          <span>{label}</span>
        </button>
      ))}
    </div>
  );
}
