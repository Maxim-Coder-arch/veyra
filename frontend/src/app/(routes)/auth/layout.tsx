import type { PropsWithChildren } from "react";

import { AuthScene } from "@/widgets/auth-scene";

export default function AuthLayout({ children }: PropsWithChildren) {
  return <AuthScene>{children}</AuthScene>;
}
