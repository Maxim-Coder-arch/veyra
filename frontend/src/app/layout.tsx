import type { Metadata } from "next";
import type { ReactNode } from "react";

import { Providers } from "./providers";

//import { LayoutTemplate } from "./layout-template";

import "./styles/css/globals.css";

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
    <html lang="ru">
        <body>
          <Providers>{children}</Providers>
        </body>
    </html>
  );
}
