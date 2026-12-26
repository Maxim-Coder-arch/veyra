const tints = [
  "violet", "lilac", "blue", "sky", "cyan", "teal",
  "rose", "magenta", "red", "orange", "amber", "green",
] as const;

export function videoCardTint(videoId: string) {
  let index = 0;
  for (let position = 0; position < videoId.length; position++) {
    index = (Math.imul(index, 31) + videoId.charCodeAt(position)) >>> 0;
  }

  return tints[index % tints.length];
}
