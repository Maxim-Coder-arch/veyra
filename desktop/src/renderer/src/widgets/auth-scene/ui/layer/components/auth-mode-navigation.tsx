import { motion, useReducedMotion } from "framer-motion";
import { useLocation } from "react-router-dom";

import { Link } from "@/shared/ui/link";

import { motionDuration, motionEase } from "@/shared/config/motion";

import styles from "../../styles/auth-scene.module.scss";

const routes = [
  { href: "/auth/login", label: "Вход" },
  { href: "/auth/register", label: "Регистрация" },
] as const;

export const AuthModeNavigation = () => {
  const { pathname } = useLocation();
  const reducedMotion = useReducedMotion();

  return (
    <nav aria-label="Вход и регистрация" className={styles.modes}>
      {routes.map(({ href, label }) => (
        <Link aria-current={pathname === href ? "page" : undefined} href={href} key={href}>
          {label}
          {pathname === href && (
            <motion.span
              aria-hidden="true"
              className={styles.modeIndicator}
              layoutId="auth-mode-indicator"
              transition={{ duration: reducedMotion ? 0 : motionDuration.normal, ease: motionEase.smooth }}
            />
          )}
        </Link>
      ))}
    </nav>
  );
};
