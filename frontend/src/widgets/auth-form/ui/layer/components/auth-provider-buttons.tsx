import { authProviders } from "../../../model/methods.data";
import type { AuthProvider } from "../../../model/types";

import styles from "../../styles/auth-form.module.scss";

export function AuthProviderButtons({ onSelect }: { onSelect: (provider: AuthProvider) => void }) {
  return (
    <div aria-label="Сторонние сервисы" className={styles.external} role="group">
      <p className={styles.separator}>Или продолжить через</p>
      <div className={styles.providers}>
        {authProviders.map((provider) => (
          <button aria-label={`Продолжить через ${provider}`} className={styles.provider} key={provider} onClick={() => onSelect(provider)} type="button">
            {provider}
          </button>
        ))}
      </div>
    </div>
  );
}
