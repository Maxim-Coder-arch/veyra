import type { ReactNode } from "react";

import { LayoutTemplate } from "@/app/layout-template";
import { NavigationBrand } from "@/widgets/app-navigation";
import { WelcomeGate } from "@/widgets/welcome-experience";

type ReadonlyChildren = Readonly<{ children: ReactNode }>

const MainLayout = ({ children }: ReadonlyChildren) => {
  return (
    <WelcomeGate brand={<NavigationBrand />}>
      <LayoutTemplate>{children}</LayoutTemplate>
    </WelcomeGate>
  );
}

export default MainLayout;