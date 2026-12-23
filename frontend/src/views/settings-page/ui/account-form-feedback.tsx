"use client";

import { useRef, useState } from "react";

import { ApiError } from "@/shared/api/http";
import { getErrorMessage, workspace } from "@/shared/ui/workspace";

type Status = { kind: "success" | "error"; message: string };

export function useAccountFeedback() {
  const submitting = useRef(false);
  const [status, setStatus] = useState<Status | null>(null);

  async function submit(action: () => Promise<unknown>, message: string, unavailableMessage?: string) {
    if (submitting.current) return false;
    submitting.current = true;
    setStatus(null);
    try {
      await action();
      setStatus({ kind: "success", message });
      return true;
    } catch (error) {
      setStatus({
        kind: "error",
        message: unavailableMessage && error instanceof ApiError && error.status === 503
          ? unavailableMessage
          : getErrorMessage(error),
      });
      return false;
    } finally {
      submitting.current = false;
    }
  }

  return { status, setStatus, submit };
}

export function AccountFeedback({ status }: { status: Status | null }) {
  if (!status) return null;
  return <p className={workspace[status.kind]} role={status.kind === "error" ? "alert" : "status"}>{status.message}</p>;
}
