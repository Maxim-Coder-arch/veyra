import { HashRouter, Outlet, Route, Routes } from "react-router-dom";

import { mockFeed } from "@/app/mocks/feed";
import { MainPage } from "@/views/main-page";
import { NotFoundPage } from "@/views/not-found-page";
import { ProfilePage } from "@/views/profile-page";

import { LayoutTemplate } from "./layout-template";

export function AppRouter() {
  return (
    <HashRouter>
      <Routes>
        <Route element={<LayoutTemplate><Outlet /></LayoutTemplate>}>
          <Route element={<MainPage {...mockFeed} />} index />
          <Route element={<ProfilePage />} path="profile" />
          <Route element={<NotFoundPage />} path="*" />
        </Route>
      </Routes>
    </HashRouter>
  );
}
