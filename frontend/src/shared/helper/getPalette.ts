const avatarPalettes = [
  ["#0f5a52", "#48a999"],
  ["#2d3f63", "#6f86c9"],
  ["#7b3f1d", "#d99a5b"],
  ["#4b2e63", "#a783c9"],
  ["#6d2f44", "#d78092"],
  ["#3f4b2b", "#91a86f"],
];

export function getPalette(name: string) {
  const sum = name
    .split("")
    .reduce((total, letter) => total + letter.charCodeAt(0), 0);

  return avatarPalettes[sum % avatarPalettes.length];
}
