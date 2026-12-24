import {
  HashRouter,
  Navigate,
  Outlet,
  Route,
  Routes,
  useParams,
  useSearchParams,
} from "react-router-dom";

import { getCreatorVideos, getVideoById, mockFeed, searchVideos } from "@/app/mocks/feed";
import { trendingTopics, trendingVideos } from "@/app/mocks/trending";
import { AuthPage } from "@/views/auth-page";
import { CreatorPage } from "@/views/creator-page";
import { DownloadPage } from "@/views/download-page";
import { MainPage } from "@/views/main-page";
import { NotFoundPage } from "@/views/not-found-page";
import { ProfilePage } from "@/views/profile-page";
import { SearchPage } from "@/views/search-page/ui/layer/search-page";
import { AccountSection } from "@/views/settings-page/ui/account-settings";
import { NotificationsSection, PrivacySection } from "@/views/settings-page/ui/policy-settings";
import { PreferencesSection } from "@/views/settings-page/ui/preferences-settings";
import { SettingsLayout } from "@/views/settings-page/ui/settings-layout";
import { StudioContent } from "@/views/studio/studio-content";
import { StudioEditVideo } from "@/views/studio/studio-edit-video";
import { StudioOverview } from "@/views/studio/studio-overview";
import { StudioSettings } from "@/views/studio/studio-settings";
import { StudioUploadPage } from "@/views/studio/studio-upload-page";
import { TrendingPage } from "@/views/trending-page";
import { VideoPage } from "@/views/video-page";
import { AuthScene } from "@/widgets/auth-scene";
import { StudioShell } from "@/widgets/studio-shell";

import { PageStub } from "@/shared/ui/page-stab";

import { LayoutTemplate } from "./layout-template";

const SearchRoute = () => {
  const [params] = useSearchParams();
  const query = (params.get("q") ?? "").trim();

  return <SearchPage query={query} videos={searchVideos(query)} />;
};

const VideoRoute = () => {
  const { id = "" } = useParams();
  const video = getVideoById(id);

  return video ? <VideoPage video={video} /> : <Navigate replace to="/404" />;
};

const AuthorRoute = () => {
  const { id = "" } = useParams();
  const creator = mockFeed.creators.find((item) => item.id === id);

  return creator ? <CreatorPage creator={creator} videos={getCreatorVideos(id)} /> : <Navigate replace to="/404" />;
};

const SettingsSectionRoute = () => {
  const { section } = useParams();

  if (section === "account") return <AccountSection />;
  if (section === "privacy") return <PrivacySection />;
  if (section === "notifications") return <NotificationsSection />;
  if (section === "preferences") return <PreferencesSection />;

  return <Navigate replace to="/404" />;
};

const StudioEditRoute = () => {
  const { id = "" } = useParams();

  return <StudioEditVideo id={id} />;
};

export const AppRouter = () => (
  <HashRouter>
    <Routes>
      <Route element={<LayoutTemplate><Outlet /></LayoutTemplate>}>
        <Route element={<MainPage {...mockFeed} />} index />
        <Route element={<AuthScene><Outlet /></AuthScene>} path="auth">
          <Route element={<AuthPage mode="login" />} path="login" />
          <Route element={<AuthPage mode="register" />} path="register" />
        </Route>
        <Route element={<SettingsLayout><Outlet /></SettingsLayout>} path="settings">
          <Route element={<ProfilePage embedded />} index />
          <Route element={<SettingsSectionRoute />} path=":section" />
        </Route>
        <Route element={<DownloadPage />} path="download" />
        <Route
          element={(
            <TrendingPage
              creators={mockFeed.creators}
              topics={trendingTopics}
              videos={trendingVideos}
            />
          )}
          path="tranding"
        />
        <Route element={<PageStub title="Shorts" />} path="shorts" />
        <Route element={<PageStub title="Стримы" />} path="streams" />
        <Route element={<PageStub title="Для вас" />} path="for-you" />
        <Route element={<PageStub title="Открытия" />} path="discover" />
        <Route element={<PageStub title="Авторы" />} path="authors" />
        <Route element={<AuthorRoute />} path="authors/:id" />
        <Route element={<SearchRoute />} path="search" />
        <Route element={<VideoRoute />} path="video/:id" />
        <Route element={<ProfilePage />} path="profile" />
      </Route>
      <Route element={<StudioShell><Outlet /></StudioShell>} path="studio">
        <Route element={<StudioOverview />} index />
        <Route element={<StudioContent />} path="content" />
        <Route element={<StudioUploadPage />} path="content/upload" />
        <Route element={<StudioEditRoute />} path="content/:id" />
        <Route element={<StudioSettings />} path="settings" />
        <Route element={<Navigate replace to="/404" />} path="*" />
      </Route>
      <Route element={<NotFoundPage />} path="404" />
      <Route element={<NotFoundPage />} path="*" />
    </Routes>
  </HashRouter>
);
