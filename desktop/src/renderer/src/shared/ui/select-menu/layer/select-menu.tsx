
import { Check, ChevronDown } from "lucide-react";
import { useEffect, useId, useRef, useState, type KeyboardEvent, type ReactNode } from "react";
import styles from "../styles/select-menu.module.scss";

interface SelectMenuProps<Value extends string> {
  label: string;
  value: Value;
  options: readonly { value: Value; label: string }[];
  onChange: (value: Value) => void;
  icon?: ReactNode;
  compact?: boolean;
  disabled?: boolean;
  placement?: "above" | "below";
}

export const SelectMenu = <Value extends string>({
  label,
  value,
  options,
  onChange,
  icon,
  compact,
  disabled,
  placement = "above",
}: SelectMenuProps<Value>) => {
  const listId = useId();
  const root = useRef<HTMLDivElement>(null);
  const trigger = useRef<HTMLButtonElement>(null);
  const list = useRef<HTMLUListElement>(null);
  const [open, setOpen] = useState(false);
  const [active, setActive] = useState(0);
  const selected = Math.max(0, options.findIndex((option) => option.value === value));

  useEffect(() => {
    if (!open) return;
    list.current?.focus();

    const closeOutside = (event: PointerEvent) => {
      if (event.target instanceof Node && !root.current?.contains(event.target)) setOpen(false);
    };

    document.addEventListener("pointerdown", closeOutside);
    return () => document.removeEventListener("pointerdown", closeOutside);
  }, [open]);

  const choose = (index: number) => {
    const option = options[index];
    if (option) onChange(option.value);
    setOpen(false);
    trigger.current?.focus();
  };

  const handleKeys = (event: KeyboardEvent<HTMLUListElement>) => {
    switch (event.key) {
      case "ArrowUp":
      case "ArrowDown": {
        event.preventDefault();
        const direction = event.key === "ArrowUp" ? -1 : 1;
        setActive((index) => (index + direction + options.length) % options.length);
        break;
      }
      case "Home":
      case "End":
        event.preventDefault();
        setActive(event.key === "Home" ? 0 : options.length - 1);
        break;
      case "Enter":
      case " ":
        event.preventDefault();
        choose(active);
        break;
      case "Escape":
        event.preventDefault();
        setOpen(false);
        trigger.current?.focus();
        break;
      case "Tab":
        setOpen(false);
        trigger.current?.focus();
        break;
    }
  };

  return (
    <div
      className={styles.select}
      data-compact={compact}
      data-placement={placement}
      onBlur={(event) => {
        if (!event.currentTarget.contains(event.relatedTarget)) setOpen(false);
      }}
      ref={root}
    >
      <button
        ref={trigger}
        className={styles.trigger}
        type="button"
        aria-label={`${label}: ${options[selected]?.label ?? ""}`}
        aria-haspopup="listbox"
        aria-expanded={open}
        aria-controls={open ? listId : undefined}
        disabled={disabled || options.length === 0}
        onClick={() => {
          setActive(selected);
          setOpen(!open);
        }}
        onKeyDown={(event) => {
          if (event.key === "ArrowDown" || event.key === "ArrowUp") {
            event.preventDefault();
            setActive(selected);
            setOpen(true);
          }
        }}
      >
        {icon}
        <span className={styles.value}>{options[selected]?.label}</span>
        <ChevronDown className={styles.chevron} aria-hidden="true" />
      </button>
      {open && (
        <ul
          aria-activedescendant={`${listId}-${active}`}
          aria-label={label}
          className={styles.options}
          id={listId}
          onKeyDown={handleKeys}
          ref={list}
          role="listbox"
          tabIndex={-1}
        >
          {options.map((option, index) => (
            <li
              aria-selected={value === option.value}
              className={styles.option}
              data-active={index === active}
              id={`${listId}-${index}`}
              key={option.value}
              onClick={() => choose(index)}
              onMouseDown={(event) => event.preventDefault()}
              onPointerMove={() => setActive(index)}
              role="option"
            >
              {option.label}
              {value === option.value && <Check aria-hidden="true" />}
            </li>
          ))}
        </ul>
      )}
    </div>
  );
};
