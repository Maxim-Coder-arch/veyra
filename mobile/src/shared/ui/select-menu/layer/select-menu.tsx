import { Check, ChevronDown } from "lucide-react-native";
import { useState, type ReactNode } from "react";
import { Modal, Pressable, Text, View } from "react-native";
import { useSafeAreaInsets } from "react-native-safe-area-context";

import { colors, sizes, spacing } from "@/shared/config/theme";
import { useFeedPalette } from "@/shared/model/appearance";

import { styles } from "../styles/select-menu.styles";

interface SelectMenuProps<Value extends string> {
  label: string;
  value: Value;
  options: readonly { value: Value; label: string }[];
  onChange: (value: Value) => void;
  icon?: ReactNode;
  compact?: boolean;
  disabled?: boolean;
  open?: boolean;
  onOpenChange?: (open: boolean) => void;
}

export function SelectMenu<Value extends string>({
  label,
  value,
  options,
  onChange,
  icon,
  compact,
  disabled,
  open,
  onOpenChange,
}: SelectMenuProps<Value>) {
  const insets = useSafeAreaInsets();
  const palette = useFeedPalette();
  const [internalOpen, setInternalOpen] = useState(false);
  const selected = options.find((option) => option.value === value);
  const isOpen = !disabled && (open ?? internalOpen);

  const setOpen = (next: boolean) => {
    if (disabled) return;
    if (open === undefined) setInternalOpen(next);
    onOpenChange?.(next);
  };

  return (
    <>
      <Pressable
        accessibilityLabel={`${label}: ${selected?.label ?? ""}`}
        accessibilityRole="button"
        accessibilityState={{ disabled }}
        disabled={disabled}
        onPress={() => setOpen(true)}
        style={({ pressed }) => [
          styles.trigger,
          compact && styles.triggerCompact,
          pressed && { backgroundColor: colors.glassWhite08 },
          disabled && { opacity: 0.5 },
        ]}
      >
        {icon}

        {!compact && <Text style={styles.value}>{selected?.label}</Text>}

        {!compact && (
          <ChevronDown color={colors.textSecondary} size={sizes.iconSm} />
        )}
      </Pressable>

      <Modal
        animationType="fade"
        onRequestClose={() => setOpen(false)}
        statusBarTranslucent
        transparent
        visible={isOpen}
      >
        <Pressable
          accessibilityLabel="Закрыть меню"
          onPress={() => setOpen(false)}
          style={styles.backdrop}
        >
          <Pressable
            onPress={(event) => event.stopPropagation()}
            style={[styles.sheet, { paddingBottom: insets.bottom + spacing[4] }]}
          >
            <Text style={styles.title}>{label}</Text>

            <View style={styles.options}>
              {options.map((option) => {
                const isSelected = option.value === value;

                return (
                  <Pressable
                    accessibilityRole="button"
                    key={option.value}
                    onPress={() => {
                      onChange(option.value);
                      setOpen(false);
                    }}
                    style={({ pressed }) => [
                      styles.option,
                      (isSelected || pressed) && styles.optionActive,
                    ]}
                  >
                    <Text
                      style={[
                        styles.optionLabel,
                        isSelected && styles.optionLabelSelected,
                      ]}
                    >
                      {option.label}
                    </Text>

                    {isSelected && (
                      <Check color={palette.accent} size={sizes.iconMd} />
                    )}
                  </Pressable>
                );
              })}
            </View>
          </Pressable>
        </Pressable>
      </Modal>
    </>
  );
}
