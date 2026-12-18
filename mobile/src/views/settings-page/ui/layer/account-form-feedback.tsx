import { useState } from "react";

import { Text } from "react-native";

import { ApiError } from "@/shared/api/http";

import { getErrorMessage, workspace } from "@/shared/ui/workspace";

type Status = { kind: "success" | "error"; message: string };

export function useAccountFeedback() {
  const [status, setStatus] = useState<Status | null>(null);

  const submit = async (action: () => Promise<unknown>, message: string) => {
    setStatus(null);

    try {
      await action();
      setStatus({ kind: "success", message });
      return true;
    } catch (error) {
      setStatus({
        kind: "error",
        message:
          error instanceof ApiError && error.status === 503
            ? "Письмо не отправлено. Сервис отправки временно недоступен."
            : getErrorMessage(error),
      });
      return false;
    }
  };

  return { status, setStatus, submit };
}

export function AccountFeedback({ status }: { status: Status | null }) {
  if (!status) return null;

  return (
    <Text
      accessibilityLiveRegion="polite"
      accessibilityRole={status.kind === "error" ? "alert" : "text"}
      style={status.kind === "error" ? workspace.error : workspace.success}
    >
      {status.message}
    </Text>
  );
}
