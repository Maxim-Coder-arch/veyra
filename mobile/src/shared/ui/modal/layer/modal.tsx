import { X } from "lucide-react-native";

import type { ReactNode } from "react";

import { Modal as NativeModal, Pressable, StyleSheet, Text, View, } from "react-native";

import { colors, sizes } from "@/shared/config/theme";

import { styles } from "../styles/modal.styles";

interface ModalProps {
  children?: ReactNode;
  onClose: () => void;
  open: boolean;
  title: string;
}

export function Modal({ children, onClose, open, title }: ModalProps) {
  return (
    <NativeModal
      animationType="fade"
      onRequestClose={onClose}
      statusBarTranslucent
      transparent
      visible={open}
    >
      <View style={styles.backdrop}>
        <Pressable
          accessibilityLabel="Закрыть"
          accessibilityRole="button"
          onPress={onClose}
          style={StyleSheet.absoluteFill}
        />

        <View accessibilityViewIsModal style={styles.dialog}>
          <View style={styles.header}>
            <Text style={styles.title}>{title}</Text>
            <Pressable
              accessibilityLabel="Закрыть"
              accessibilityRole="button"
              onPress={onClose}
              style={({ pressed }) => [
                styles.close,
                pressed && styles.closePressed,
              ]}
            >
              <X color={colors.textSecondary} size={sizes.iconMd} />
            </Pressable>
          </View>

          <View style={styles.body}>{children}</View>
        </View>
      </View>
    </NativeModal>
  );
}
