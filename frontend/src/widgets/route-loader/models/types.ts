import type { Variants } from "framer-motion";

export interface LoaderBar {
  id: number;
  peak: number;
  delay: number;
}

export interface LoaderVariantSet {
  overlay: Variants;
  bar: Variants;
  label: Variants;
}

export interface LoaderWaveProps {
  variants: Variants;
}

export interface LoaderLabelProps {
  label: string;
  variants: Variants;
}