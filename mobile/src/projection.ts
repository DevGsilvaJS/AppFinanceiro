import type { RecurringEntry, Transaction } from './api/types';
import { isPersonalExpense } from './balance';
import { monthKey } from './format';

export type ProjectionMonthRef = {
  year: number;
  month: number;
  key: string;
};

export type ProjectionFixedLine = {
  entryId: string;
  description: string;
  amount: number;
  type: 'Income' | 'Expense';
};

export type ProjectionTransactionLine = {
  transactionId: string;
  description: string;
  amount: number;
  date: string;
  creditCardId: string | null;
  installmentNumber: number;
  installmentCount: number;
};

export type ProjectionMonth = {
  year: number;
  month: number;
  key: string;
  fixedExpense: number;
  fixedIncome: number;
  installmentExpense: number;
  launchedExpense: number;
  expenseTotal: number;
  projectionNet: number;
  fixedExpenseLines: ProjectionFixedLine[];
  fixedIncomeLines: ProjectionFixedLine[];
  installmentLines: ProjectionTransactionLine[];
  launchedExpenseLines: ProjectionTransactionLine[];
};

export function monthRef(year: number, month: number): ProjectionMonthRef {
  const key = `${year}-${String(month).padStart(2, '0')}`;
  return { year, month, key };
}

export function shiftMonth(year: number, month: number, delta: number) {
  const date = new Date(Date.UTC(year, month - 1 + delta, 1));
  return monthRef(date.getUTCFullYear(), date.getUTCMonth() + 1);
}

export function projectionMonthRange(pastMonths: number, futureMonths: number) {
  const today = new Date();
  const start = shiftMonth(today.getUTCFullYear(), today.getUTCMonth() + 1, -pastMonths);
  const items: ProjectionMonthRef[] = [];
  let cursor = start;
  const total = pastMonths + futureMonths + 1;
  for (let index = 0; index < total; index += 1) {
    items.push(cursor);
    cursor = shiftMonth(cursor.year, cursor.month, 1);
  }
  return items;
}

function entryApplies(entry: RecurringEntry, ref: ProjectionMonthRef) {
  if (!entry.isActive) return false;
  return ref.key >= monthKey(entry.startsOn);
}

export function buildProjectionMonth(
  ref: ProjectionMonthRef,
  entries: RecurringEntry[],
  transactions: Transaction[],
): ProjectionMonth {
  const fixedExpenseLines = entries
    .filter((entry) => entry.type === 'Expense' && entryApplies(entry, ref))
    .map((entry) => ({
      entryId: entry.id,
      description: entry.description,
      amount: entry.amount,
      type: 'Expense' as const,
    }));
  const fixedIncomeLines = entries
    .filter((entry) => entry.type === 'Income' && entryApplies(entry, ref))
    .map((entry) => ({
      entryId: entry.id,
      description: entry.description,
      amount: entry.amount,
      type: 'Income' as const,
    }));

  const launched = transactions
    .filter(
      (transaction) =>
        transaction.status !== 'Cancelled'
        && isPersonalExpense(transaction)
        && monthKey(transaction.date) === ref.key,
    )
  const launchedExpenseLines: ProjectionTransactionLine[] = launched.map((transaction) => ({
    transactionId: transaction.id,
    description: transaction.description,
    amount: transaction.amount,
    date: transaction.date,
    creditCardId: transaction.creditCardId,
    installmentNumber: transaction.installmentNumber,
    installmentCount: transaction.installmentCount,
  }));

  const installmentLines = launchedExpenseLines.filter((line) => line.creditCardId);
  const fixedExpense = fixedExpenseLines.reduce((sum, line) => sum + line.amount, 0);
  const fixedIncome = fixedIncomeLines.reduce((sum, line) => sum + line.amount, 0);
  const installmentExpense = installmentLines.reduce((sum, line) => sum + line.amount, 0);
  const launchedExpense = launchedExpenseLines.reduce((sum, line) => sum + line.amount, 0);
  // Todas as despesas suas no mês: fixos cadastrados + lançamentos pessoais (conta/cartão, sem terceiros).
  const expenseTotal = fixedExpense + launchedExpense;
  // Saldo previsto: salário/receitas fixas menos despesas (pode ficar negativo).
  const projectionNet = fixedIncome - expenseTotal;

  return {
    year: ref.year,
    month: ref.month,
    key: ref.key,
    fixedExpense,
    fixedIncome,
    installmentExpense,
    launchedExpense,
    expenseTotal,
    projectionNet,
    fixedExpenseLines,
    fixedIncomeLines,
    installmentLines,
    launchedExpenseLines,
  };
}

export function buildProjection(
  entries: RecurringEntry[],
  transactions: Transaction[],
  pastMonths = 2,
  futureMonths = 11,
) {
  return projectionMonthRange(pastMonths, futureMonths).map((ref) =>
    buildProjectionMonth(ref, entries, transactions),
  );
}