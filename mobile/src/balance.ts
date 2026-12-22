import type { Account, CreditCard, ThirdParty, Transaction } from './api/types';
import { monthKey } from './format';

function cents(value: number) {
  return Math.round(value * 100);
}

function fromCents(value: number) {
  return value / 100;
}

export function signedAmount(transaction: Transaction) {
  return transaction.type === 'Income' ? transaction.amount : -transaction.amount;
}

export function compareTransactionsByRecency(left: Transaction, right: Transaction) {
  const byCreated = right.createdAt.localeCompare(left.createdAt);
  if (byCreated !== 0) return byCreated;
  const byDate = right.date.localeCompare(left.date);
  if (byDate !== 0) return byDate;
  return right.id.localeCompare(left.id);
}

export function recentTransactions(transactions: Transaction[], limit = 5) {
  return [...transactions].sort(compareTransactionsByRecency).slice(0, limit);
}

export function isPersonalExpense(transaction: Transaction) {
  return transaction.type === 'Expense' && !transaction.thirdPartyId;
}

export function monthCashFlow(transactions: Transaction[], month: string) {
  const items = transactions.filter(
    (transaction) =>
      transaction.status === 'Completed' && monthKey(transaction.date) === month,
  );
  const income = items
    .filter((transaction) => transaction.type === 'Income')
    .reduce((total, transaction) => total + cents(transaction.amount), 0);
  const expense = items
    .filter(isPersonalExpense)
    .reduce((total, transaction) => total + cents(transaction.amount), 0);
  return fromCents(income - expense);
}

export function monthIncome(transactions: Transaction[], month: string) {
  const items = transactions.filter(
    (transaction) =>
      transaction.status === 'Completed'
      && transaction.type === 'Income'
      && monthKey(transaction.date) === month,
  );
  return fromCents(items.reduce((total, transaction) => total + cents(transaction.amount), 0));
}

export function monthPersonalExpense(transactions: Transaction[], month: string) {
  const items = transactions.filter(
    (transaction) =>
      transaction.status === 'Completed'
      && isPersonalExpense(transaction)
      && monthKey(transaction.date) === month,
  );
  return fromCents(items.reduce((total, transaction) => total + cents(transaction.amount), 0));
}

export function accountBalance(account: Account, transactions: Transaction[]) {
  const movement = transactions
    .filter(
      (transaction) =>
        transaction.accountId === account.id && transaction.status === 'Completed',
    )
    .reduce((total, transaction) => total + cents(signedAmount(transaction)), 0);

  return fromCents(cents(account.initialBalance) + movement);
}

export function cardCommitted(card: CreditCard, transactions: Transaction[]) {
  const movement = transactions
    .filter(
      (transaction) =>
        transaction.creditCardId === card.id && transaction.status !== 'Cancelled',
    )
    .reduce((total, transaction) => total + cents(transaction.amount), 0);

  return fromCents(movement);
}

export function thirdPartyOwed(partyId: string, transactions: Transaction[]) {
  const movement = transactions
    .filter(
      (transaction) =>
        transaction.thirdPartyId === partyId && transaction.status !== 'Cancelled',
    )
    .reduce((total, transaction) => total + cents(transaction.amount), 0);

  return fromCents(movement);
}

export function thirdPartyPurchaseCount(partyId: string, transactions: Transaction[]) {
  const purchases = new Set(
    transactions
      .filter(
        (transaction) =>
          transaction.thirdPartyId === partyId && transaction.status !== 'Cancelled',
      )
      .map((transaction) => transaction.installmentGroupId ?? transaction.id),
  );

  return purchases.size;
}

export function movementDetailLines(
  transaction: Transaction,
  categoryName: string,
  accounts: Pick<Account, 'id' | 'name' | 'type' | 'agency' | 'accountNumber'>[],
  cards: Pick<CreditCard, 'id' | 'name'>[],
  people: Pick<ThirdParty, 'id' | 'name'>[] = [],
) {
  const lines = [`Categoria: ${categoryName}`];

  if (transaction.type === 'Expense') {
    if (transaction.creditCardId) {
      lines.push(`Cartão: ${cardLabel(transaction, cards)}`);
    } else if (transaction.accountId) {
      const account = accounts.find((item) => item.id === transaction.accountId);
      lines.push(`Conta: ${account?.name ?? 'Conta'}`);
    }

    if (transaction.thirdPartyId) {
      const person = people.find((item) => item.id === transaction.thirdPartyId)?.name ?? 'Terceiro';
      lines.push(`Terceiro: ${person}`);
    }

    return lines;
  }

  if (transaction.creditCardId) return lines;

  const account = accounts.find((item) => item.id === transaction.accountId);
  if (!account) return lines;

  if (account.type === 'Checking') {
    const agency = account.agency?.trim() || '—';
    const accountNumber = account.accountNumber?.trim() || '—';
    lines.push(`Descrição: ${account.name} · Ag.: ${agency} · Cc: ${accountNumber}`);
  } else {
    lines.push(`Descrição: ${account.name}`);
  }

  return lines;
}

export function movementOrigin(
  transaction: Transaction,
  accounts: Pick<Account, 'id' | 'name'>[],
  cards: Pick<CreditCard, 'id' | 'name'>[],
  people: Pick<ThirdParty, 'id' | 'name'>[] = [],
) {
  const place = transaction.creditCardId
    ? cardLabel(transaction, cards)
    : (accounts.find((item) => item.id === transaction.accountId)?.name ?? 'Conta');

  if (!transaction.thirdPartyId) return place;

  const person =
    people.find((item) => item.id === transaction.thirdPartyId)?.name ?? 'Terceiro';
  return `Despesa de terceiros · ${person} · ${place}`;
}

function cardLabel(transaction: Transaction, cards: Pick<CreditCard, 'id' | 'name'>[]) {
  const card = cards.find((item) => item.id === transaction.creditCardId);
  const parcel =
    transaction.installmentCount > 1
      ? ` ${transaction.installmentNumber}/${transaction.installmentCount}`
      : '';
  return `${card?.name ?? 'Cartão'}${parcel}`;
}

export function totalBalance(accounts: Account[], transactions: Transaction[]) {
  return fromCents(
    accounts.reduce(
      (total, account) => total + cents(accountBalance(account, transactions)),
      0,
    ),
  );
}
