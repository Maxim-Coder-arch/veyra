import type { ReactNode } from "react";

import { LayoutTemplate } from "@/app/layout-template";
import { NavigationBrand } from "@/widgets/app-navigation";
import { WelcomeGate } from "@/widgets/welcome-experience";

export default function MainLayout({ children }: Readonly<{ children: ReactNode }>) {
  return (
    <WelcomeGate brand={<NavigationBrand />}>
      <LayoutTemplate>{children}</LayoutTemplate>
    </WelcomeGate>
  );
}
