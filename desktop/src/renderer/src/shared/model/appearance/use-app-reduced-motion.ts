import { MotionConfigContext, useReducedMotion } from "framer-motion";
import { useContext } from "react";

export const useAppReducedMotion = () => {
  const systemReduced = useReducedMotion();
  const { reducedMotion } = useContext(MotionConfigContext);
  return reducedMotion === "always" || Boolean(systemReduced);
};
