import type { AccountType, EntryType, Relationship, TransactionStatus } from './api/types';

export const accountTypes: { value: AccountType; label: string }[] = [
  { value: 'Wallet', label: 'Carteira' },
  { value: 'Checking', label: 'Conta corrente' },
  { value: 'Savings', label: 'Poupança' },
];

export const entryTypes: { value: EntryType; label: string }[] = [
  { value: 'Income', label: 'Receita' },
  { value: 'Expense', label: 'Despesa' },
];

export const relationships: { value: Relationship; label: string }[] = [
  { value: 'Spouse', label: 'Cônjuge' },
  { value: 'Mother', label: 'Mãe' },
  { value: 'Father', label: 'Pai' },
  { value: 'Child', label: 'Filho(a)' },
  { value: 'Sibling', label: 'Irmão(ã)' },
  { value: 'Other', label: 'Outro' },
];

export const transactionStatuses: { value: TransactionStatus; label: string }[] = [
  { value: 'Completed', label: 'Concluída' },
  { value: 'Pending', label: 'Pendente' },
  { value: 'Cancelled', label: 'Cancelada' },
];

export const cardColors = [
  { value: '#1A1A1A', label: 'Preto' },
  { value: '#1D4ED8', label: 'Azul' },
  { value: '#EC7000', label: 'Laranja' },
  { value: '#820AD1', label: 'Roxo' },
  { value: '#146B52', label: 'Verde' },
  { value: '#D4A017', label: 'Amarelo' },
] as const;

export function defaultCardColor() {
  return cardColors.find((item) => item.label === 'Verde')!.value;
}

export function resolveCardColor(color: string | null | undefined) {
  const fallback = defaultCardColor();
  if (!color?.trim()) return fallback;

  let normalized = color.trim().toUpperCase();
  if (!normalized.startsWith('#')) normalized = `#${normalized}`;

  const match = cardColors.find((item) => item.value.toUpperCase() === normalized);
  return match?.value ?? fallback;
}

export const categoryColors = [
  { value: '#146B52', label: 'Verde' },
  { value: '#0F6E56', label: 'Verde-escuro' },
  { value: '#1D4ED8', label: 'Azul' },
  { value: '#7C3AED', label: 'Roxo' },
  { value: '#C2410C', label: 'Laranja' },
  { value: '#B45309', label: 'Âmbar' },
  { value: '#BE123C', label: 'Rosa' },
  { value: '#334155', label: 'Ardósia' },
];

export const categoryIcons = [
  { id: 'wallet', label: 'Carteira' },
  { id: 'cash', label: 'Dinheiro' },
  { id: 'card', label: 'Cartão' },
  { id: 'cart', label: 'Compras' },
  { id: 'home', label: 'Casa' },
  { id: 'food', label: 'Comida' },
  { id: 'bus', label: 'Transporte' },
  { id: 'health', label: 'Saúde' },
];

export function labelOf<T extends string>(
  options: { value: T; label: string }[],
  value: T,
) {
  return options.find((option) => option.value === value)?.label ?? value;
}

export function iconLabel(icon: string) {
  return categoryIcons.find((item) => item.id === icon)?.label ?? icon;
}
