import type { Metadata } from "next";
import type { ReactNode } from "react";

import "./styles/css/globals.css";
import { FeedNavigation } from "@/widgets/app-navigation";
import { AppHeader } from "@/widgets/app-header";

export const metadata: Metadata = {
  title: {
    default: "veyra — видеоплатформа",
    template: "%s — veyra",
  },
  description:
    "Видеоплатформа veyra: лента, карточки видео, поиск и просмотр.",
};

const RootLayout = ({
  children,
}: Readonly<{
  children: ReactNode;
}>) => {
  return (
    <html lang="ru">
      <body>
        {children}
      </body>
    </html>
  );
}

export default RootLayout;