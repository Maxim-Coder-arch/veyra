import { Inter_400Regular } from "@expo-google-fonts/inter/400Regular";
import { Inter_500Medium } from "@expo-google-fonts/inter/500Medium";
import { Inter_600SemiBold } from "@expo-google-fonts/inter/600SemiBold";
import { Inter_700Bold } from "@expo-google-fonts/inter/700Bold";
import { Inter_800ExtraBold } from "@expo-google-fonts/inter/800ExtraBold";
import { useFonts } from "expo-font";
import { Stack } from "expo-router";
import { StatusBar } from "expo-status-bar";
import { SafeAreaProvider } from "react-native-safe-area-context";

import { colors } from "@/shared/config/theme";
import { ErrorPage } from "@/views/error-page";

export function ErrorBoundary({
  error,
  retry,
}: {
  error: Error & { digest?: string };
  retry: () => Promise<void>;
}) {
  return (
    <ErrorPage
      digest={error.digest}
      onRetry={() => {
        void retry();
      }}
    />
  );
}

import { Providers } from "./providers";

export default function RootLayout() {
  const [fontsLoaded] = useFonts({
    Inter_400Regular,
    Inter_500Medium,
    Inter_600SemiBold,
    Inter_700Bold,
    Inter_800ExtraBold,
  });

  if (!fontsLoaded) return null;

  return (
    <SafeAreaProvider>
      <Providers>
        <StatusBar style="light" />

        <Stack
          screenOptions={{
            headerShown: false,
            contentStyle: { backgroundColor: colors.blackSoft },
          }}
        >
          <Stack.Screen name="(main)" />
          <Stack.Screen name="auth" />
          <Stack.Screen name="studio" />
        </Stack>
      </Providers>
    </SafeAreaProvider>
  );
}
