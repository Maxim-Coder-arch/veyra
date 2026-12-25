"use client";

import { useQuery } from "@tanstack/react-query";
import { usePathname, useRouter } from "next/navigation";
import { useEffect, useRef, useState, type ReactNode } from "react";

import { preferencesResource } from "@/entities/user-settings";
import { usesLightPalette } from "@/shared/config/navigation";
import { useCurrentUser } from "@/shared/model/auth";

import { WelcomeExperience } from "./welcome-experience";
import styles from "./welcome-experience.module.scss";

const STORAGE_KEY = "veyra-welcome-seen";

type WelcomeDecision =
  | { kind: "pending" }
  | { kind: "content" }
  | { kind: "welcome"; entry: string };
let shownInDocument = false;

function alreadySeen() {
  if (shownInDocument) return true;
  try {
    return window.localStorage.getItem(STORAGE_KEY) === "true";
  } catch {
    return false;
  }
}

function rememberWelcome() {
  shownInDocument = true;
  try {
    window.localStorage.setItem(STORAGE_KEY, "true");
  } catch {
    // The in-memory marker still prevents another appearance in this document.
  }
}

export function WelcomeGate({ children, brand }: { children: ReactNode; brand: ReactNode }) {
  const pathname = usePathname();
  const router = useRouter();
  const viewer = useCurrentUser();
  const lightPalette = usesLightPalette(pathname);
  const preference = preferencesResource.options(viewer.data?.id ?? "");
  const preferences = useQuery({ ...preference, enabled: lightPalette && preference.enabled });
  const appearancePending = lightPalette && Boolean(viewer.data && preferences.isPending);
  const bypass = pathname.startsWith("/auth/") || pathname === "/studio" || pathname.startsWith("/studio/");
  const [decision, setDecision] = useState<WelcomeDecision>({ kind: "pending" });
  const decided = useRef(false);

  useEffect(() => {
    if (decided.current || (!bypass && (viewer.isPending || appearancePending))) return;
    decided.current = true;

    if (bypass || viewer.data || alreadySeen()) {
      setDecision({ kind: "content" });
    } else {
      rememberWelcome();
      setDecision({ kind: "welcome", entry: pathname });
    }
  }, [appearancePending, bypass, pathname, viewer.data, viewer.isPending]);

  useEffect(() => {
    if (decision.kind === "welcome" && decision.entry !== pathname) {
      setDecision({ kind: "content" });
    }
  }, [decision, pathname]);

  function skip() {
    rememberWelcome();
    setDecision({ kind: "content" });
  }

  if (bypass || decision.kind === "content") return children;

  if (decision.kind === "pending") {
    return <main aria-busy="true" aria-label="Открываем Veyra" className={styles.pending} data-light-palette={lightPalette || undefined} />;
  }

  if (decision.entry !== pathname) return children;

  return <WelcomeExperience brand={brand} onSkip={skip} onStart={() => {
    if (pathname === "/") skip();
    else router.push("/");
  }} />;
}
