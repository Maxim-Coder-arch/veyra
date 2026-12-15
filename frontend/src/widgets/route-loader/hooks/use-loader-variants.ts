import { useReducedMotion } from "framer-motion";

import { getLoaderVariants } from "../helpers/get-loader-variants";

export function useLoaderVariants() {
  const reducedMotion = useReducedMotion();

  return getLoaderVariants(Boolean(reducedMotion));
}