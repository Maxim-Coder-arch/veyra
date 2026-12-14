import type { CSSProperties } from "react";

import { getInitials } from "@/shared/helper/getInitials";
import { getPalette } from "@/shared/helper/getPalette";

import styles from "./Avatar.module.css";

type AvatarProps = {
  name: string;
  src?: string;
  size?: "sm" | "md" | "lg";
};

export function Avatar({ name, src, size = "md" }: AvatarProps) {
  const [from, to] = getPalette(name);
  const style = {
    "--avatar-from": from,
    "--avatar-to": to,
  } as CSSProperties;

  return (
    <span
      className={`${styles["avatar"]} ${styles[size]}`}
      style={style}
      aria-hidden="true"
    >
      {src ? <img src={src} alt="" /> : getInitials(name)}
    </span>
  );
}
