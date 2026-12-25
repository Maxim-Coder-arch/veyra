import type { Metadata } from "next";
import type { ReactNode } from "react";

import { defaultTheme, themeBootstrapScript } from "@/shared/model/appearance/themes";

import { Providers } from "./providers";

//import { LayoutTemplate } from "./layout-template";

import "./styles/css/globals.css";
import "./styles/scss/theme.scss";

export const metadata: Metadata = {
  title: {
    default: "veyra — видеоплатформа",
    template: "%s — veyra",
  },
  description:
    "Видеоплатформа veyra: лента, карточки видео, поиск и просмотр.",
};

export default function RootLayout({ children }: Readonly<{ children: ReactNode }>) {
  return (
    <html data-theme={defaultTheme} lang="ru" suppressHydrationWarning>
        <head><script dangerouslySetInnerHTML={{ __html: themeBootstrapScript }} /></head>
        <body>
          <Providers>{children}</Providers>
        </body>
    </html>
  );
}
