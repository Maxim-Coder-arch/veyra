import aboveTheClouds from "../../../assets/media/above-the-clouds.webp";
import afterDark from "../../../assets/media/after-dark.webp";
import anna from "../../../assets/media/anna.webp";
import berries from "../../../assets/media/berries.webp";
import blueHour from "../../../assets/media/blue-hour.webp";
import city from "../../../assets/media/city.webp";
import desert from "../../../assets/media/desert.webp";
import editorialLake from "../../../assets/media/editorial-lake.webp";
import forest from "../../../assets/media/forest.webp";
import golden from "../../../assets/media/golden.webp";
import horizon from "../../../assets/media/horizon.webp";
import leo from "../../../assets/media/leo.webp";
import lighthouse from "../../../assets/media/lighthouse.webp";
import mark from "../../../assets/media/mark.webp";
import mira from "../../../assets/media/mira.webp";
import openSea from "../../../assets/media/open-sea.webp";
import rain from "../../../assets/media/rain.webp";
import roads from "../../../assets/media/roads.webp";
import snow from "../../../assets/media/snow.webp";
import sofia from "../../../assets/media/sofia.webp";
import steps from "../../../assets/media/steps.webp";
import tide from "../../../assets/media/tide.webp";
import wild from "../../../assets/media/wild.webp";

const media = {
  "above-the-clouds": aboveTheClouds,
  "after-dark": afterDark,
  anna,
  berries,
  "blue-hour": blueHour,
  city,
  desert,
  "editorial-lake": editorialLake,
  forest,
  golden,
  horizon,
  leo,
  lighthouse,
  mark,
  mira,
  "open-sea": openSea,
  rain,
  roads,
  snow,
  sofia,
  steps,
  tide,
  wild,
} as const;

export type MediaKey = keyof typeof media;

export function resolveMedia(path: string): number {
  const key = path.split("/").pop()?.replace(/\.\w+$/, "") ?? "";

  return media[key as MediaKey] ?? aboveTheClouds;
}
