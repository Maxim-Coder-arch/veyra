import type { Metadata } from "next";

import { DownloadPage } from "@/views/download-page";

export const metadata: Metadata = {
  title: "Скачать",
  description: "Приложения Veyra для Windows, Android, iOS, macOS и Linux.",
};

export default function DownloadRoute() {
  return <DownloadPage />;
}
