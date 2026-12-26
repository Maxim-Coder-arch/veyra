import type { PropsWithChildren } from "react";

import { AuthScene } from "@/widgets/auth-scene";

const AuthLayout = ({ children }: PropsWithChildren) => {
  return (
    <AuthScene>
      {children}
    </AuthScene>
  )
}

export default AuthLayout;