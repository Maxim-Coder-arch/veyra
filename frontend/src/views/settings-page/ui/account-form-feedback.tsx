"use client";

import { useState } from "react";

import { ApiError } from "@/shared/api/http";
import { getErrorMessage, workspace } from "@/shared/ui/workspace";

type Status = { kind: "success" | "error"; message: string };

export function useAccountFeedback() {
  const [status, setStatus] = useState<Status | null>(null);

  async function submit(action: () => Promise<unknown>, message: string) {
    setStatus(null);
    try {
      await action();
      setStatus({ kind: "success", message });
      return true;
    } catch (error) {
      setStatus({
        kind: "error",
        message: error instanceof ApiError && error.status === 503
          ? "Письмо не отправлено. Сервис отправки временно недоступен."
          : getErrorMessage(error),
      });
      return false;
    }
  }

  return { status, setStatus, submit };
}

export function AccountFeedback({ status }: { status: Status | null }) {
  if (!status) return null;
  return <p className={workspace[status.kind]} role={status.kind === "error" ? "alert" : "status"}>{status.message}</p>;
}
