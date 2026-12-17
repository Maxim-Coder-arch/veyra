"use client";

import { MotionConfigContext, useReducedMotion } from "framer-motion";
import { useContext } from "react";

export function useAppReducedMotion() {
  const systemReduced = useReducedMotion();
  const { reducedMotion } = useContext(MotionConfigContext);
  return reducedMotion === "always" || Boolean(systemReduced);
}
