const coverPalettes = [
  ["#2f3f4f", "#1b242c"],
  ["#3b2f4a", "#201a29"],
  ["#4a3b2a", "#241c14"],
  ["#2f4a3e", "#17261f"],
  ["#4a2f36", "#25161a"],
  ["#2f3b4a", "#171e26"],
  ["#403a2c", "#211e16"],
  ["#3a2f2f", "#1f1717"],
];

export function getCoverPalette(id: string) {
  const sum = id
    .split("")
    .reduce((total, symbol) => total + symbol.charCodeAt(0), 0);

  return coverPalettes[sum % coverPalettes.length];
}
