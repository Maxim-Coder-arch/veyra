"use client";

import Image from "next/image";
import Link from "next/link";
import { ArrowRight } from "lucide-react";
import { useEffect, type ReactNode } from "react";

import { welcomeFrames } from "../model/frames";
import { useWelcomeTimeline } from "../model/use-welcome-timeline";
import styles from "./welcome-experience.module.scss";

export function WelcomeExperience({ brand, onSkip, onStart }: {
  brand: ReactNode;
  onSkip: () => void;
  onStart: () => void;
}) {
  const { scope, ready, reduced } = useWelcomeTimeline();

  useEffect(() => {
    scope.current?.focus({ preventScroll: true });
  }, [scope]);

  return (
    <main aria-label="Добро пожаловать в Veyra" className={styles.scene} data-motion={!reduced}
      ref={scope} tabIndex={-1} onKeyDown={(event) => {
        if (event.key === "Escape") {
          event.preventDefault();
          onSkip();
        }
      }}>
      <div aria-hidden="true" className={styles.world} data-welcome-world>
        {welcomeFrames.map(({ id, src }) => (
          <div className={styles.frame} data-welcome-frame={id} key={id}>
            <Image alt="" fill loading="eager" sizes="(max-width: 640px) 48vw, 36vw" src={src} />
          </div>
        ))}
      </div>

      <button className={styles.skip} data-welcome-skip onClick={onSkip} type="button">Пропустить</button>

      <div className={styles.content}>
        <div aria-hidden="true" className={styles.brandAnchor} data-welcome-brand inert>
          <div className={styles.logo} data-welcome-logo>{brand}</div>
        </div>

        <h1 className={styles.message} data-welcome-message>Мир, который<br /> хочется открывать.</h1>

        <div className={styles.actions} data-welcome-actions inert={!ready}>
          <button className={styles.primary} onClick={onStart} type="button">
            Начать смотреть <ArrowRight aria-hidden="true" />
          </button>
          <Link className={styles.secondary} href="/auth/login">Войти в аккаунт</Link>
        </div>
      </div>
    </main>
  );
}
