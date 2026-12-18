import { Eye, EyeOff } from "lucide-react";
import { useId, useState, type ComponentProps } from "react";

import styles from "../../styles/auth-form.module.scss";

interface AuthFieldProps extends Omit<ComponentProps<"input">, "id"> {
  label: string;
  hint?: string;
}

export const AuthField = ({ label, hint, type = "text", ...props }: AuthFieldProps) => {
  const id = useId();
  const [visible, setVisible] = useState(false);
  const isPassword = type === "password";
  const VisibilityIcon = visible ? EyeOff : Eye;

  return (
    <div className={styles.field}>
      <label htmlFor={id}>{label}</label>
      <div className={styles.inputWrap}>
        <input
          aria-describedby={hint ? `${id}-hint` : undefined}
          className={styles.input}
          data-reveal={isPassword}
          id={id}
          type={isPassword && visible ? "text" : type}
          {...props}
        />
        {isPassword && (
          <button
            aria-controls={id}
            aria-label={visible ? `Скрыть: ${label.toLowerCase()}` : `Показать: ${label.toLowerCase()}`}
            className={styles.reveal}
            onClick={() => setVisible((current) => !current)}
            type="button"
          >
            <VisibilityIcon aria-hidden="true" />
          </button>
        )}
      </div>
      {hint && (
        <p className={styles.hint} id={`${id}-hint`}>
          {hint}
        </p>
      )}
    </div>
  );
};
