export type PlayerShortcut =
  | { action: "play" | "mute" | "fullscreen" | "escape" }
  | { action: "seekBy" | "volumeBy" | "seekRatio"; value: number };

export function playerShortcut(code: string): PlayerShortcut | undefined {
  switch (code) {
    case "Space":
    case "KeyK": return { action: "play" };
    case "KeyM": return { action: "mute" };
    case "KeyF": return { action: "fullscreen" };
    case "Escape": return { action: "escape" };
    case "ArrowLeft": return { action: "seekBy", value: -5 };
    case "ArrowRight": return { action: "seekBy", value: 5 };
    case "KeyJ": return { action: "seekBy", value: -10 };
    case "KeyL": return { action: "seekBy", value: 10 };
    case "ArrowUp": return { action: "volumeBy", value: 0.05 };
    case "ArrowDown": return { action: "volumeBy", value: -0.05 };
    case "Home": return { action: "seekRatio", value: 0 };
    case "End": return { action: "seekRatio", value: 1 };
    default: {
      const digit = /^(?:Digit|Numpad)([0-9])$/.exec(code);
      if (digit) return { action: "seekRatio", value: Number(digit[1]) / 10 };
    }
  }
}

export function acceptsPlayerShortcut(event: KeyboardEvent, mini: boolean, inside: boolean) {
  if (event.defaultPrevented || event.isComposing || event.altKey || event.ctrlKey || event.metaKey ||
      event.shiftKey || (mini && !inside)) return false;

  const target = event.target;
  if (!(target instanceof Element)) return true;

  if (target.closest(
    "input, textarea, select, [contenteditable]:not([contenteditable=false]), [role=textbox], " +
    "[role=combobox], [role=slider], [role=menu], dialog[open]",
  )) return false;

  return !((event.code === "Space" || event.key === " ") && target.closest("button, a, summary"));
}
