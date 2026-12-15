import { Slot } from "expo-router";

import { AuthScene } from "@/widgets/auth-scene";

export default function AuthLayout() {
  return (
    <AuthScene>
      <Slot />
    </AuthScene>
  );
}
