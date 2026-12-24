import { QueryClient, QueryClientProvider, useQuery } from "@tanstack/react-query";
import { useEffect, useState, type PropsWithChildren } from "react";

import { setAccessToken, setSessionExpiredHandler } from "@/shared/api/http";
import { authKeys, currentUserQueryOptions } from "@/shared/model/auth";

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
      <SessionBootstrap />
      <SettingsPreferences />
      {children}
    </QueryClientProvider>
  );
}
