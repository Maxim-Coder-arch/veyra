import { useQuery } from "@tanstack/react-query";

import { Monitor } from "lucide-react-native";

import { useState } from "react";

import { Pressable, Text, View } from "react-native";

import { sessionsOptions } from "@/entities/user-settings";

import type { useAccountActions } from "@/features/user-settings/use-account-actions";

import { colors, sizes } from "@/shared/config/theme";

import { Modal } from "@/shared/ui/modal";

import { WorkspaceError, WorkspaceLoading, workspace, } from "@/shared/ui/workspace";

import { AccountFeedback, useAccountFeedback, } from "./account-form-feedback";

import { styles } from "../styles/settings-page.styles";

export function formatAccountDate(date: string | null) {
  if (!date) return "—";

  const parsed = new Date(date);

  if (Number.isNaN(parsed.getTime())) return "—";

  const day = String(parsed.getDate()).padStart(2, "0");
  const month = String(parsed.getMonth() + 1).padStart(2, "0");
  const hours = String(parsed.getHours()).padStart(2, "0");
  const minutes = String(parsed.getMinutes()).padStart(2, "0");

  return `${day}.${month}.${parsed.getFullYear()}, ${hours}:${minutes}`;
}

export function AccountSessions({
  userId,
  action,
}: {
  userId: string;
  action: ReturnType<typeof useAccountActions>["sessions"];
}) {
  const list = useQuery(sessionsOptions(userId));
  const [open, setOpen] = useState(false);
  const feedback = useAccountFeedback();
  const others = list.data?.some(({ isCurrent }) => !isCurrent) ?? false;

  const revoke = async () => {
    if (action.isPending) return;

    const saved = await feedback.submit(
      async () => {
        await action.mutateAsync();
      },
      "Остальные сессии завершены.",
    );

    if (saved) setOpen(false);
  };

  return (
    <View style={workspace.panel}>
      <Text style={workspace.sectionTitle}>Активные сессии</Text>

      {list.isPending ? (
        <WorkspaceLoading label="Загрузка сессий" rows={1} />
      ) : list.isError ? (
        <WorkspaceError
          error={list.error}
          onRetry={() => void list.refetch()}
        />
      ) : list.data.length ? (
        <View style={styles.sessionList}>
          {list.data.map((session) => (
            <View key={session.id} style={styles.session}>
              <View style={workspace.row}>
                <Text style={styles.sessionTitle}>
                  {session.isCurrent ? "Текущая сессия" : "Другая сессия"}
                </Text>
                <Text style={styles.sessionMeta}>
                  {session.ipAddress || "IP неизвестен"}
                </Text>
              </View>
              <Text style={styles.sessionMeta}>
                {session.userAgent || "Устройство неизвестно"}
              </Text>
              <Text style={styles.sessionMeta}>
                Вход {formatAccountDate(session.createdAt)} · Действует до{" "}
                {formatAccountDate(session.expiresAt)}
              </Text>
            </View>
          ))}
        </View>
      ) : (
        <Text style={styles.note}>Активных сессий нет.</Text>
      )}

      {!open && <AccountFeedback status={feedback.status} />}

      <View style={workspace.actions}>
        <Pressable
          accessibilityRole="button"
          accessibilityState={{
            disabled: !others || action.isPending || list.isError,
          }}
          disabled={!others || action.isPending || list.isError}
          onPress={() => {
            feedback.setStatus(null);
            setOpen(true);
          }}
          style={({ pressed }) => [
            workspace.button,
            pressed && workspace.buttonPressed,
            (!others || action.isPending || list.isError) &&
              workspace.disabled,
          ]}
        >
          <Monitor color={colors.textPrimary} size={sizes.iconSm} />
          <Text style={workspace.buttonText}>
            Завершить остальные сессии
          </Text>
        </Pressable>
      </View>

      <Modal
        onClose={() => {
          if (!action.isPending) setOpen(false);
        }}
        open={open}
        title="Завершить остальные сессии?"
      >
        <View style={workspace.sectionHeading}>
          <Text style={workspace.body}>
            На других устройствах потребуется повторный вход. Если одно из них
            попытается обновить завершённую сессию, сервер может запросить
            повторный вход и здесь.
          </Text>
          <AccountFeedback status={feedback.status} />
          <View style={workspace.actions}>
            <Pressable
              accessibilityRole="button"
              disabled={action.isPending}
              onPress={() => setOpen(false)}
              style={({ pressed }) => [
                workspace.button,
                pressed && workspace.buttonPressed,
              ]}
            >
              <Text style={workspace.buttonText}>Отмена</Text>
            </Pressable>
            <Pressable
              accessibilityRole="button"
              accessibilityState={{
                disabled: action.isPending,
                busy: action.isPending,
              }}
              disabled={action.isPending}
              onPress={() => void revoke()}
              style={({ pressed }) => [
                workspace.danger,
                pressed && workspace.dangerPressed,
                action.isPending && workspace.disabled,
              ]}
            >
              <Text style={workspace.dangerText}>
                {action.isPending ? "Завершаем…" : "Завершить сессии"}
              </Text>
            </Pressable>
          </View>
        </View>
      </Modal>
    </View>
  );
}
