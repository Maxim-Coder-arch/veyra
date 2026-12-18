import {
  HashRouter,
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
import { MainPage } from "@/views/main-page";
import { NotFoundPage } from "@/views/not-found-page";
import { ProfilePage } from "@/views/profile-page";
import { SearchPage } from "@/views/search-page/ui/layer/search-page";
import { TrendingPage } from "@/views/trending-page";
import { VideoPage } from "@/views/video-page";
import { AuthScene } from "@/widgets/auth-scene";

import { LayoutTemplate } from "./layout-template";

function SearchRoute() {
  const [searchParams] = useSearchParams();
  const raw = searchParams.get("q");
  const query = typeof raw === "string" ? raw.trim() : "";

  return <SearchPage query={query} videos={searchVideos(query)} />;
}

function VideoRoute() {
  const { id } = useParams();
  const video = id ? getVideoById(id) : undefined;

  if (!video) return <NotFoundPage />;

  return <VideoPage video={video} />;
}

function AuthorRoute() {
  const { id } = useParams();
  const creator = mockFeed.creators.find((item) => item.id === id);

  if (!creator || !id) return <NotFoundPage />;

  return <CreatorPage creator={creator} videos={getCreatorVideos(id)} />;
}

function TrendingRoute() {
  return (
    <TrendingPage
      creators={mockFeed.creators}
      topics={trendingTopics}
      videos={trendingVideos}
    />
  );
}

export function AppRouter() {
  return (
    <HashRouter>
      <Routes>
        <Route element={<LayoutTemplate><Outlet /></LayoutTemplate>}>
          <Route element={<MainPage {...mockFeed} />} index />
          <Route element={<ProfilePage />} path="profile" />
          <Route element={<TrendingRoute />} path="tranding" />
          <Route element={<SearchRoute />} path="search" />
          <Route element={<VideoRoute />} path="video/:id" />
          <Route element={<AuthorRoute />} path="authors/:id" />
          <Route element={<AuthScene><Outlet /></AuthScene>} path="auth">
            <Route element={<AuthPage mode="login" />} path="login" />
            <Route element={<AuthPage mode="register" />} path="register" />
          </Route>
        </Route>

        <Route element={<NotFoundPage />} path="*" />
      </Routes>
    </HashRouter>
  );
}
