import type { Metadata } from "next";

import { UserLibrary } from "@/views/user-library";

export const metadata: Metadata = { 
  title: "Ваша библиотека" 
}

const LibraryRoute = () => {
  return (
    <UserLibrary />
  )
}

export default LibraryRoute;