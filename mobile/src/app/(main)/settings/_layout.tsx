import { Slot } from "expo-router";

import { SettingsLayout } from "@/views/settings-page";

export default function SettingsGroupLayout() {
  return (
    <SettingsLayout>
      <Slot />
    </SettingsLayout>
  );
}
