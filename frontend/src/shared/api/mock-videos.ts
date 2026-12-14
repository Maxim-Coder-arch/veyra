import type { Video } from "@/entities/video";
import { daysAgo } from "@/shared/helper/daysAgo";

export const MOCK_VIDEOS: Video[] = [
  {
    id: "desk-setup",
    title: "Рабочий стол, за которым хочется остаться",
    description:
      "Свет, полка и кабель-менеджмент — без дорогих столов и лишних проводов.",
    duration: 728,
    views: 28_400,
    publishedAt: daysAgo(1),
    category: "Технологии",
    author: {
      id: "anya-kovaleva",
      name: "Аня Ковалёва",
    },
  },
  {
    id: "morning-embankment",
    title: "Утренний город без людей: прогулка по набережной",
    description: "Пять километров по набережной до того, как город проснулся.",
    duration: 542,
    views: 11_900,
    publishedAt: daysAgo(2),
    category: "Путешествия",
    author: {
      id: "mark-vetrov",
      name: "Марк Ветров",
    },
  },
  {
    id: "js-cycles",
    title: "JavaScript с нуля: циклы, которые наконец понятны",
    description:
      "Циклы for, while и do…while на понятных примерах. Без магии и страшных терминов.",
    duration: 1330,
    views: 45_600,
    publishedAt: daysAgo(2),
    category: "Образование",
    author: {
      id: "code-with-liza",
      name: "Код с Лизой",
    },
  },
  {
    id: "pasta-15",
    title: "Паста за 15 минут: без лишней посуды и драмы",
    description: "Паста, чеснок, томаты и одна кастрюля. Ужин почти без усилий.",
    duration: 612,
    views: 87_300,
    publishedAt: daysAgo(3),
    category: "Развлечения",
    author: {
      id: "timur-eats",
      name: "Тимур Ест",
    },
  },
  {
    id: "new-season-review",
    title: "Новый сезон: честный обзор игры, в которую я не верил",
    description:
      "Прошли сюжет, посмотрели на баги и решили, стоит ли покупать сезон.",
    duration: 1680,
    views: 152_000,
    publishedAt: daysAgo(4),
    category: "Игры",
    author: {
      id: "pixel",
      name: "Пиксель",
    },
  },
  {
    id: "december-headphones",
    title: "Что звучит в наушниках в декабре",
    description: "Собираю спокойный плейлист для последних недель года.",
    duration: 958,
    views: 32_100,
    publishedAt: daysAgo(5),
    category: "Музыка",
    author: {
      id: "sonya-playlist",
      name: "Соня Плейлист",
    },
  },
  {
    id: "workout-15",
    title: "15 минут тренировки, для которой не нужен зал",
    description: "Короткая тренировка дома: разминка, круг силовых и растяжка.",
    duration: 905,
    views: 22_700,
    publishedAt: daysAgo(6),
    category: "Спорт",
    author: {
      id: "dvizh",
      name: "Движ",
    },
  },
  {
    id: "sunset-sky",
    title: "Почему небо меняет цвет на закате",
    description:
      "Почему закат оранжевый, а небо над ним синее? Объясняю на пальцах.",
    duration: 486,
    views: 67_100,
    publishedAt: daysAgo(7),
    category: "Наука",
    author: {
      id: "prosto-o-slozhnom",
      name: "Просто о сложном",
    },
  },
  {
    id: "ceramics-day",
    title: "Один день в керамической мастерской",
    description:
      "Глина, гончарный круг и простая посуда, которая получается с третьего раза.",
    duration: 1124,
    views: 9_800,
    publishedAt: daysAgo(9),
    category: "Развлечения",
    author: {
      id: "lena-lepit",
      name: "Лена Лепит",
    },
  },
  {
    id: "mini-pc",
    title: "Собираем мини-ПК для монтажа без лишних деталей",
    description:
      "Тихий корпус, быстрый диск и минимум проводов. Сборка для монтажа.",
    duration: 1542,
    views: 18_300,
    publishedAt: daysAgo(12),
    category: "Технологии",
    author: {
      id: "sergey-shema",
      name: "Сергей Схема",
    },
  },
  {
    id: "road-playlist",
    title: "Плейлист для дороги: 40 минут спокойного инди",
    description: "Инди, немного электроники и дорога за город.",
    duration: 2400,
    views: 25_400,
    publishedAt: daysAgo(14),
    category: "Музыка",
    author: {
      id: "sonya-playlist",
      name: "Соня Плейлист",
    },
  },
  {
    id: "phone-video",
    title: "Как я снимаю видео на телефон и не стесняюсь этого",
    description:
      "Раскадровка, свет из окна и монтаж в телефоне — честный опыт новичка.",
    duration: 845,
    views: 41_200,
    publishedAt: daysAgo(18),
    category: "Образование",
    author: {
      id: "anya-kovaleva",
      name: "Аня Ковалёва",
    },
  },
];
