import { Stack } from "expo-router";

import { colors } from "@/shared/config/theme";
import { StudioShell } from "@/widgets/studio-shell";

export default function StudioLayout() {
  return (
    <StudioShell>
      <Stack
        screenOptions={{
          headerShown: false,
          contentStyle: { backgroundColor: colors.graphite950 },
        }}
      />
    </StudioShell>
  );
}
