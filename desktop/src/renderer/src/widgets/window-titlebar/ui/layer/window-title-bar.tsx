import { Copy, Minus, Square, X } from "lucide-react";
import { useEffect, useState } from "react";

import styles from "../styles/window-title-bar.module.scss";

const WindowTitleBarInner = ({
  controls,
}: {
  controls: NonNullable<Window["api"]>["windowControls"];
}) => {
  const [maximized, setMaximized] = useState(false);

  useEffect(() => {
    let active = true;

    void controls.isMaximized().then((value) => {
      if (active) setMaximized(value);
    });

    const unsubscribe = controls.onMaximizedChange((value) => {
      if (active) setMaximized(value);
    });

    return () => {
      active = false;
      unsubscribe();
    };
  }, [controls]);

  return (
    <div className={styles.bar}>
      <div className={styles.controls}>
        <button
          aria-label="Свернуть окно"
          className={styles.control}
          onClick={() => void controls.minimize()}
          type="button"
        >
          <Minus aria-hidden="true" />
        </button>

        <button
          aria-label={maximized ? "Восстановить окно" : "Развернуть окно"}
          className={styles.control}
          onClick={() => void controls.toggleMaximize()}
          type="button"
        >
          {maximized ? <Copy aria-hidden="true" /> : <Square aria-hidden="true" />}
        </button>

        <button
          aria-label="Закрыть окно"
          className={`${styles.control} ${styles.close}`}
          onClick={() => void controls.close()}
          type="button"
        >
          <X aria-hidden="true" />
        </button>
      </div>
    </div>
  );
};

export const WindowTitleBar = () => {
  const controls = window.api?.windowControls;

  if (!controls) return null;

  return <WindowTitleBarInner controls={controls} />;
};
