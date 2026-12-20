import type { Metadata } from "next";

import { UserLibrary } from "@/views/user-library";

export const metadata: Metadata = { title: "Ваша библиотека" };

export default function LibraryRoute() {
  return <UserLibrary />;
}
