import type { Metadata } from "next";

import { ProfilePage } from "@/views/profile-page";

export const metadata: Metadata = {
  title: "Профиль",
  description: "Управление профилем: аватар, имя пользователя, описание и основная информация аккаунта.",
};

const ProfileRoute = () => {
  return (
    <ProfilePage />
  )
}

export default ProfileRoute;