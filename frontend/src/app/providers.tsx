"use client";

import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { useEffect, useState, type ReactNode } from "react";

import { PlayerHost } from "@/features/video-playback";
import { setAccessToken, setSessionExpiredHandler } from "@/shared/api/http";
import { authKeys } from "@/shared/model/auth";

import { SettingsPreferences } from "./settings-preferences";

export function Providers({ children }: { children: ReactNode }) {
  const [queryClient] = useState(
    () =>
      new QueryClient({
        defaultOptions: {
          queries: {
            retry: false,
            refetchOnWindowFocus: false,
          },
        },
      }),
  );

  useEffect(() => {
    setSessionExpiredHandler(() => {
      setAccessToken(null);
      queryClient.setQueryData(authKeys.me, null);
    });

    return () => setSessionExpiredHandler(null);
  }, [queryClient]);

  return (
    <QueryClientProvider client={queryClient}>
      <SettingsPreferences><PlayerHost>{children}</PlayerHost></SettingsPreferences>
    </QueryClientProvider>
  );
}
