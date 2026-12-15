import type { Creator } from "@/entities/creator";
import type { FeaturedVideoData, FeedVideo } from "@/entities/video";

const anna: Creator = {
  id: "anna",
  name: "Анна Волкова",
  channel: "Полевые заметки",
  avatar: "/media/anna.webp",
  description: "Снимает горные тропы, леса и места, до которых лучше добираться пешком.",
};

const mark: Creator = {
  id: "mark",
  name: "Марк Левин",
  channel: "Город в кадре",
  avatar: "/media/mark.webp",
  description: "Снимает вечерние улицы, отражения и меняющийся городской свет.",
};

const mira: Creator = {
  id: "mira",
  name: "Мира Соколова",
  channel: "Дикий ритм",
  avatar: "/media/mira.webp",
  description: "Снимает дикие берега, воду и всё, что меняется вместе с погодой.",
};

const leo: Creator = {
  id: "leo",
  name: "Лев Орлов",
  channel: "Записки в пути",
  avatar: "/media/leo.webp",
  description: "Документирует путешествия по дорогам, островам и горным перевалам.",
};

const sofia: Creator = {
  id: "sofia",
  name: "София Нова",
  channel: "Медленный свет",
  avatar: "/media/sofia.webp",
  description: "Наблюдает за тем, как свет меняет знакомые пейзажи.",
};

const creators = [anna, mark, mira, leo, sofia];

function media(id: string) {
  return { id, image: `/media/${id}.webp` };
}

const mountains: FeaturedVideoData = {
  ...media("above-the-clouds"),
  title: "Выше облаков",
  description: "Путешествие туда, где горные вершины первыми встречают рассвет.",
  author: anna,
  duration: "0:12",
  views: "128 тыс. просмотров",
};

const night: FeaturedVideoData = {
  ...media("after-dark"),
  title: "Ночной город",
  description: "Неон, мокрые тротуары и тишина улиц, когда город сбавляет темп.",
  author: mark,
  duration: "0:12",
  views: "96 тыс. просмотров",
};

const ocean: FeaturedVideoData = {
  ...media("blue-hour"),
  title: "Синий час",
  description: "Волны у самого берега в те минуты, когда день уступает место ночи.",
  author: mira,
  duration: "0:12",
  views: "84 тыс. просмотров",
};

const featured = [mountains, night, ocean];

const popular: FeedVideo[] = [
  {
    ...media("roads"),
    title: "Дорога через горы",
    author: leo,
    duration: "0:12",
    views: "112 тыс. просмотров",
  },
  {
    ...media("golden"),
    title: "Пока горит горизонт",
    author: sofia,
    duration: "0:12",
    views: "87 тыс. просмотров",
  },
  {
    ...media("city"),
    title: "Город после дождя",
    author: mark,
    duration: "0:12",
    views: "76 тыс. просмотров",
  },
  {
    ...media("forest"),
    title: "В глубине леса",
    author: anna,
    duration: "0:10",
    views: "64 тыс. просмотров",
  },
  ocean,
  {
    ...media("desert"),
    title: "На краю пустыни",
    author: leo,
    duration: "0:12",
    views: "42 тыс. просмотров",
  },
];

const shorts: FeedVideo[] = [
  { ...media("rain"), title: "Капли на стекле", author: mark, duration: "0:08", vertical: true },
  { ...media("snow"), title: "Первый снег", author: sofia, duration: "0:12", vertical: true },
  { ...media("wild"), title: "Озеро у гор", author: anna, duration: "0:12", vertical: true },
  { ...media("steps"), title: "Вдоль берега", author: mira, duration: "0:12", vertical: true },
  { ...media("lighthouse"), title: "На острове", author: leo, duration: "0:12", vertical: true },
  { ...media("tide"), title: "На камнях", author: mira, duration: "0:12", vertical: true },
  { ...media("berries"), title: "Лесные ягоды", author: anna, duration: "0:12", vertical: true },
];

const discoveries: FeedVideo[] = [
  {
    ...media("open-sea"),
    title: "У открытого моря",
    author: mira,
    duration: "0:12",
    views: "38 тыс. просмотров",
  },
  {
    ...media("horizon"),
    title: "Последний свет",
    author: sofia,
    duration: "0:12",
    views: "29 тыс. просмотров",
  },
  mountains,
  night,
];

export const mockFeed = {
  creators,
  featured,
  popular,
  shorts,
  discoveries,
  artwork: "/media/editorial-lake.webp",
};

export function getCreatorVideos(creatorId: string) {
  const videos = new Map<string, FeedVideo>();

  for (const video of [...featured, ...popular, ...discoveries, ...shorts]) {
    if (video.author.id === creatorId) videos.set(video.id, video);
  }

  return Array.from(videos.values());
}

export function getAllVideos(): readonly FeedVideo[] {
  const videos = new Map<string, FeedVideo>();

  for (const video of [...featured, ...popular, ...discoveries, ...shorts]) {
    videos.set(video.id, video);
  }

  return Array.from(videos.values());
}

export function getVideoById(id: string) {
  return getAllVideos().find((video) => video.id === id);
}

export function searchVideos(query: string): readonly FeedVideo[] {
  const normalized = query.trim().toLowerCase();

  if (!normalized) return [];

  return getAllVideos().filter((video) =>
    `${video.title} ${video.author.name}`.toLowerCase().includes(normalized),
  );
}
