const moneyFormat = new Intl.NumberFormat('pt-BR', {
  style: 'currency',
  currency: 'BRL',
});

export function formatMoney(value: number) {
  return moneyFormat.format(value);
}

export function firstName(name: string | null | undefined) {
  const word = name?.trim().split(/\s+/)[0];
  return word ?? '';
}

const monthNames = [
  'Janeiro',
  'Fevereiro',
  'Março',
  'Abril',
  'Maio',
  'Junho',
  'Julho',
  'Agosto',
  'Setembro',
  'Outubro',
  'Novembro',
  'Dezembro',
];

export function monthLabel(month: number, year: number) {
  const name = monthNames[Math.max(1, Math.min(12, month)) - 1] ?? String(month);
  return `${name} ${year}`;
}

export function formatDate(value: string) {
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return value;
  const day = String(date.getUTCDate()).padStart(2, '0');
  const month = String(date.getUTCMonth() + 1).padStart(2, '0');
  return `${day}/${month}/${date.getUTCFullYear()}`;
}

const maxMoneyDigits = 18;

export function maskMoney(value: string, options?: { allowNegative?: boolean }) {
  const negative = options?.allowNegative === true && value.trim().startsWith('-');
  const rawDigits = value.replace(/\D/g, '');
  if (!rawDigits) return negative ? '-' : '';

  const digits = rawDigits.replace(/^0+/, '').slice(0, maxMoneyDigits);
  if (!digits) return negative ? '-0,00' : '0,00';

  const padded = digits.padStart(3, '0');
  const cents = padded.slice(-2);
  const whole = padded.slice(0, -2);
  const grouped = whole.replace(/\B(?=(\d{3})+(?!\d))/g, '.');
  return `${negative ? '-' : ''}${grouped},${cents}`;
}

export function splitInstallments(total: number, count: number) {
  const cents = Math.round(total * 100);
  const base = Math.floor(cents / count);
  const remainder = cents - base * count;
  return Array.from({ length: count }, (_, index) => (base + (index === 0 ? remainder : 0)) / 100);
}

export function parseMoney(value: string): number | null {
  const trimmed = value.replace(/R\$/gi, '').replace(/\s/g, '');
  if (!trimmed || trimmed === '-') return null;

  let normalized = trimmed;
  if (normalized.includes(',')) {
    normalized = normalized.replace(/\./g, '').replace(',', '.');
  } else if (/^-?\d{1,3}(\.\d{3})+$/.test(normalized)) {
    normalized = normalized.replace(/\./g, '');
  }

  if (!/^-?\d+(\.\d{1,2})?$/.test(normalized)) return null;
  const amount = Number(normalized);
  return Number.isFinite(amount) ? amount : null;
}

export function todayInput() {
  const now = new Date();
  const day = String(now.getDate()).padStart(2, '0');
  const month = String(now.getMonth() + 1).padStart(2, '0');
  return `${day}/${month}/${now.getFullYear()}`;
}

export function parseBrazilianDate(value: string) {
  const match = /^(\d{2})\/(\d{2})\/(\d{4})$/.exec(value.trim());
  if (!match) return null;

  const day = Number(match[1]);
  const month = Number(match[2]);
  const year = Number(match[3]);
  const date = new Date(Date.UTC(year, month - 1, day));
  const valid =
    date.getUTCFullYear() === year && date.getUTCMonth() === month - 1 && date.getUTCDate() === day;
  if (!valid) return null;

  return `${match[3]}-${match[2]}-${match[1]}`;
}

export function toUtcNoon(date: string) {
  return `${date}T12:00:00Z`;
}

export function monthKey(value: string) {
  return value.slice(0, 7);
}

export type TransactionPeriodFilter = 'Day' | 'Last7' | 'Last15' | 'CurrentMonth' | 'Custom';

export function transactionCalendarDay(isoDateTime: string) {
  return isoDateTime.slice(0, 10);
}

function addUtcDays(isoDate: string, delta: number) {
  const [year, month, day] = isoDate.split('-').map(Number);
  const date = new Date(Date.UTC(year, month - 1, day + delta));
  return date.toISOString().slice(0, 10);
}

export function resolveTransactionPeriodRange(
  period: TransactionPeriodFilter,
  customStart?: string,
  customEnd?: string,
): { start: string; end: string } | null {
  const today = parseBrazilianDate(todayInput());
  if (!today) return null;

  if (period === 'Day') return { start: today, end: today };
  if (period === 'Last7') return { start: addUtcDays(today, -6), end: today };
  if (period === 'Last15') return { start: addUtcDays(today, -14), end: today };
  if (period === 'CurrentMonth') {
    const [year, month] = today.split('-');
    const lastDay = new Date(Date.UTC(Number(year), Number(month), 0)).getUTCDate();
    return {
      start: `${year}-${month}-01`,
      end: `${year}-${month}-${String(lastDay).padStart(2, '0')}`,
    };
  }
  if (period === 'Custom') {
    const start = customStart ? parseBrazilianDate(customStart) : null;
    const end = customEnd ? parseBrazilianDate(customEnd) : null;
    if (!start || !end || start > end) return null;
    return { start, end };
  }

  return null;
}

export function isTransactionInPeriod(
  transactionDate: string,
  range: { start: string; end: string },
) {
  const day = transactionCalendarDay(transactionDate);
  return day >= range.start && day <= range.end;
}

export function countLabel(count: number, singular: string, plural: string) {
  return `${count} ${count === 1 ? singular : plural}`;
}
