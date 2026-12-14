import { getInitials } from "@/shared/lib/format";

import styles from "./Avatar.module.css";

const avatarPalettes = [
  ["#0f5a52", "#48a999"],
  ["#2d3f63", "#6f86c9"],
  ["#7b3f1d", "#d99a5b"],
  ["#4b2e63", "#a783c9"],
  ["#6d2f44", "#d78092"],
  ["#3f4b2b", "#91a86f"],
];

function getPalette(name) {
  const sum = name
    .split("")
    .reduce((total, letter) => total + letter.charCodeAt(0), 0);

  return avatarPalettes[sum % avatarPalettes.length];
}

export function Avatar({ name, src, size = "md" }) {
  const [from, to] = getPalette(name);
  const style = {
    "--avatar-from": from,
    "--avatar-to": to,
  };

  return (
    <span
      className={`${styles.avatar} ${styles[size]}`}
      style={style}
      aria-hidden="true"
    >
      {src ? <img src={src} alt="" /> : getInitials(name)}
    </span>
  );
}
