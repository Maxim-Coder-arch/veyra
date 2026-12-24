import { QueryClient, QueryClientProvider, useQuery } from "@tanstack/react-query";
import { useEffect, useState, type PropsWithChildren } from "react";

import { setSessionExpiredHandler } from "@/shared/api/http";
import { clearAuthSession, currentUserQueryOptions } from "@/shared/model/auth";

import { SettingsPreferences } from "./settings-preferences";

function SessionBootstrap() {
  useQuery(currentUserQueryOptions);
  return null;
}

export function Providers({ children }: PropsWithChildren) {
  const [queryClient] = useState(
    () =>
      new QueryClient({
        defaultOptions: {
          queries: {
            retry: false,
            staleTime: 30_000,
            gcTime: 5 * 60_000,
            refetchOnWindowFocus: false,
          },
        },
      }),
  );

  useEffect(() => {
    setSessionExpiredHandler(() => {
      clearAuthSession(queryClient);
    });

    return () => setSessionExpiredHandler(null);
  }, [queryClient]);

  return (
    <QueryClientProvider client={queryClient}>
      <SessionBootstrap />
      <SettingsPreferences />
      {children}
    </QueryClientProvider>
  );
}
