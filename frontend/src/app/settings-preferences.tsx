"use client";

import { useQuery } from "@tanstack/react-query";
import { MotionConfig } from "framer-motion";
import { useEffect, type ReactNode } from "react";

import { preferencesResource } from "@/entities/user-settings";
import { useThemeStore } from "@/shared/model/appearance";
import { useCurrentUser } from "@/shared/model/auth";

import "./styles/scss/settings-motion.scss";

export function SettingsPreferences({ children }: { children: ReactNode }) {
  const { data: user } = useCurrentUser();
  const { data } = useQuery(preferencesResource.options(user?.id ?? ""));
  const theme = data?.theme;
  const language = data?.language ?? "ru";
  const reduceMotion = data?.reduceMotion ?? false;
  const setTheme = useThemeStore((state) => state.setTheme);

  useEffect(() => {
    if (theme) setTheme(theme);
  }, [setTheme, theme]);

  useEffect(() => {
    document.documentElement.lang = language;
  }, [language]);

  useEffect(() => {
    document.documentElement.toggleAttribute("data-reduce-motion", reduceMotion);
    return () => document.documentElement.removeAttribute("data-reduce-motion");
  }, [reduceMotion]);

  return <MotionConfig reducedMotion={reduceMotion ? "always" : "user"}>{children}</MotionConfig>;
}
