const BANK_ACCENTS: [RegExp, string][] = [
  [/nubank|nu bank/i, '#820AD1'],
  [/\bc6\b|c6 bank/i, '#1A1A1A'],
  [/itau|itaú/i, '#EC7000'],
  [/inter\b/i, '#FF7A00'],
  [/bradesco/i, '#CC092F'],
  [/santander/i, '#EC0000'],
  [/caixa/i, '#005CA9'],
];

export function creditCardAccentColor(name: string, chosenColor?: string | null) {
  if (chosenColor) return chosenColor;
  for (const [pattern, color] of BANK_ACCENTS) {
    if (pattern.test(name)) return color;
  }
  let hash = 0;
  for (let index = 0; index < name.length; index += 1) {
    hash = name.charCodeAt(index) + ((hash << 5) - hash);
  }
  const hue = Math.abs(hash) % 360;
  return `hsl(${hue}, 55%, 42%)`;
}