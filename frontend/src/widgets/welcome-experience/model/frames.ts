import { motionOffset } from "@/shared/config/motion";

const path = "/welcome/frames";

export const welcomeFrames = [
  { id: "coast", src: `${path}/105891.jpg`, x: -motionOffset.md, y: motionOffset.sm },
  { id: "traveler", src: `${path}/2151383056.jpg`, x: motionOffset.md, y: -motionOffset.sm },
  { id: "mountains", src: `${path}/94639.jpg`, x: -motionOffset.sm, y: -motionOffset.md },
  { id: "city", src: `${path}/2151642653.jpg`, x: motionOffset.md, y: -motionOffset.sm },
  { id: "waterfall", src: `${path}/2151428438.jpg`, x: -motionOffset.md, y: motionOffset.sm },
  { id: "interior", src: `${path}/2150666437.jpg`, x: motionOffset.md, y: motionOffset.sm },
  { id: "portal", src: `${path}/2151239092.jpg`, x: -motionOffset.sm, y: motionOffset.md },
  { id: "portrait", src: `${path}/2151916010.jpg`, x: motionOffset.sm, y: motionOffset.md },
] as const;
