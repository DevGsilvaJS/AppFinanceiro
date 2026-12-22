import { apiUrl } from '../config';
import { request } from './client';
import type {
  Account,
  Category,
  CreateAccountInput,
  CreateCategoryInput,
  CreateCreditCardInput,
  UpdateAccountInput,
  UpdateCategoryInput,
  UpdateCreditCardInput,
  CreateTransactionInput,
  CreateThirdPartyInput,
  CreditCard,
  CreditCardStatement,
  FamilyMember,
  Health,
  PagedResult,
  RecurringEntry,
  RecurringOccurrence,
  SaveFamilyMemberInput,
  ReceiveThirdPartyReceivableInput,
  ThirdParty,
  ThirdPartyReceivableStatus,
  Transaction,
  UpdateRecurringEntryInput,
} from './types';

const pageSize = 100;

async function listAll<T>(path: string) {
  const first = await request<PagedResult<T>>(
    `${path}?page=1&pageSize=${pageSize}`,
  );
  const items = [...first.items];
  const pages = Math.ceil(first.totalCount / Math.max(first.pageSize, 1));

  for (let page = 2; page <= pages; page += 1) {
    const next = await request<PagedResult<T>>(
      `${path}?page=${page}&pageSize=${pageSize}`,
    );
    items.push(...next.items);
  }

  return items;
}

export function getHealth() {
  return fetch(`${apiUrl}/api/health`, { headers: { Accept: 'application/json' } }).then(
    async (response) => {
      if (!response.ok && response.status !== 503) {
        throw new Error(`A API respondeu com o status ${response.status}.`);
      }
      return (await response.json()) as Health;
    },
  );
}

export function listAccounts() {
  return listAll<Account>('/api/accounts');
}

export function createAccount(input: CreateAccountInput) {
  return request<Account>('/api/accounts', {
    method: 'POST',
    body: JSON.stringify(input),
  });
}

export function updateAccount(id: string, input: UpdateAccountInput) {
  return request<Account>(`/api/accounts/${id}`, {
    method: 'PUT',
    body: JSON.stringify(input),
  });
}

export function deleteAccount(id: string) {
  return request<void>(`/api/accounts/${id}`, { method: 'DELETE' });
}

export function listCreditCards() {
  return listAll<CreditCard>('/api/credit-cards');
}

export function createCreditCard(input: CreateCreditCardInput) {
  return request<CreditCard>('/api/credit-cards', {
    method: 'POST',
    body: JSON.stringify(input),
  });
}

export function updateCreditCard(id: string, input: UpdateCreditCardInput) {
  return request<CreditCard>(`/api/credit-cards/${id}`, {
    method: 'PUT',
    body: JSON.stringify(input),
  });
}

export function deleteCreditCard(id: string) {
  return request<void>(`/api/credit-cards/${id}`, { method: 'DELETE' });
}

export function getCreditCardStatement(creditCardId: string, year: number, month: number) {
  return request<CreditCardStatement>(
    `/api/credit-cards/${creditCardId}/statement?year=${year}&month=${month}`,
  );
}

export function receiveThirdPartyReceivable(id: string, input: ReceiveThirdPartyReceivableInput) {
  return request<{ status: ThirdPartyReceivableStatus }>(`/api/third-party-receivables/${id}/receive`, {
    method: 'POST',
    body: JSON.stringify(input),
  });
}

export function reactivateThirdPartyReceivable(id: string) {
  return request<{ status: ThirdPartyReceivableStatus }>(`/api/third-party-receivables/${id}/reactivate`, {
    method: 'POST',
    body: JSON.stringify({}),
  });
}

export function listCategories() {
  return listAll<Category>('/api/categories');
}

export function createCategory(input: CreateCategoryInput) {
  return request<Category>('/api/categories', {
    method: 'POST',
    body: JSON.stringify(input),
  });
}

export function updateCategory(id: string, input: UpdateCategoryInput) {
  return request<Category>(`/api/categories/${id}`, {
    method: 'PUT',
    body: JSON.stringify(input),
  });
}

export function deleteCategory(id: string) {
  return request<void>(`/api/categories/${id}`, { method: 'DELETE' });
}

export function listFamilyMembers() {
  return listAll<FamilyMember>('/api/family-members');
}

export function createFamilyMember(input: SaveFamilyMemberInput) {
  return request<FamilyMember>('/api/family-members', {
    method: 'POST',
    body: JSON.stringify(input),
  });
}

export function updateFamilyMember(id: string, input: SaveFamilyMemberInput) {
  return request<FamilyMember>(`/api/family-members/${id}`, {
    method: 'PUT',
    body: JSON.stringify(input),
  });
}

export function deleteFamilyMember(id: string) {
  return request<void>(`/api/family-members/${id}`, { method: 'DELETE' });
}

export function listThirdParties() {
  return listAll<ThirdParty>('/api/third-parties');
}

export function createThirdParty(input: CreateThirdPartyInput) {
  return request<ThirdParty>('/api/third-parties', {
    method: 'POST',
    body: JSON.stringify(input),
  });
}

export function updateThirdParty(id: string, input: CreateThirdPartyInput) {
  return request<ThirdParty>(`/api/third-parties/${id}`, {
    method: 'PUT',
    body: JSON.stringify(input),
  });
}

export function deleteThirdParty(id: string) {
  return request<void>(`/api/third-parties/${id}`, { method: 'DELETE' });
}

export function listTransactions() {
  return listAll<Transaction>('/api/transactions');
}

export function createTransaction(input: CreateTransactionInput) {
  return request<Transaction>('/api/transactions', {
    method: 'POST',
    body: JSON.stringify(input),
  });
}

export function listRecurringEntries() {
  return listAll<RecurringEntry>('/api/recurring-entries');
}

export function getRecurringEntry(id: string) {
  return request<RecurringEntry>(`/api/recurring-entries/${id}`);
}

export function updateRecurringEntry(id: string, input: UpdateRecurringEntryInput) {
  return request<RecurringEntry>(`/api/recurring-entries/${id}`, {
    method: 'PUT',
    body: JSON.stringify(input),
  });
}

export function deleteRecurringEntry(id: string) {
  return request<void>(`/api/recurring-entries/${id}`, { method: 'DELETE' });
}

export function listRecurringOccurrences(year?: number, month?: number) {
  const query = new URLSearchParams();
  if (year) query.set('year', String(year));
  if (month) query.set('month', String(month));
  const suffix = query.toString() ? `?${query.toString()}` : '';
  return request<RecurringOccurrence[]>(`/api/recurring-entries/occurrences${suffix}`);
}

export function postRecurringOccurrence(id: string, accountId: string) {
  return request<RecurringOccurrence>(`/api/recurring-entries/occurrences/${id}/post`, {
    method: 'POST',
    body: JSON.stringify({ accountId }),
  });
}
