export type AccountType = 'Wallet' | 'Checking' | 'Savings';
export type EntryType = 'Income' | 'Expense';
export type TransactionStatus = 'Pending' | 'Completed' | 'Cancelled';
export type RecurringOccurrenceStatus = 'Pending' | 'Posted';
export type Relationship = 'Spouse' | 'Mother' | 'Father' | 'Child' | 'Sibling' | 'Other';

export type PagedResult<T> = {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
};

export type Account = {
  id: string;
  userId: string;
  name: string;
  type: AccountType;
  initialBalance: number;
  createdAt: string;
  isActive: boolean;
  agency: string | null;
  accountNumber: string | null;
};

export type Category = {
  id: string;
  userId: string;
  name: string;
  type: EntryType;
  color: string;
  icon: string;
  isActive: boolean;
};

export type CreditCard = {
  id: string;
  userId: string;
  name: string;
  color?: string;
  limit: number;
  closingDay: number;
  dueDay: number;
  createdAt: string;
  isActive: boolean;
};

export type FamilyMember = {
  id: string;
  userId: string;
  name: string;
  email: string;
  relationship: Relationship;
  createdAt: string;
  updatedAt: string;
};

export type ThirdParty = {
  id: string;
  userId: string;
  name: string;
  defaultReceivingAccountId: string | null;
  createdAt: string;
  updatedAt: string;
};

export type ThirdPartyReceivableStatus = 'Pending' | 'PartiallyReceived' | 'Received';

export type CreditCardStatementPayment = {
  id: string;
  amount: number;
  receivedAt: string;
  accountId: string;
  incomeTransactionId: string;
};

export type CreditCardStatementReceivable = {
  id: string;
  status: ThirdPartyReceivableStatus;
  amountDue: number;
  amountReceived: number;
  remaining: number;
  payments: CreditCardStatementPayment[];
};

export type CreditCardStatementLine = {
  transactionId: string;
  description: string;
  amount: number;
  date: string;
  installmentNumber: number;
  installmentCount: number;
  thirdPartyId: string | null;
  thirdPartyName: string | null;
  receivable: CreditCardStatementReceivable | null;
};

export type CreditCardStatement = {
  creditCardId: string;
  creditCardName: string;
  year: number;
  month: number;
  closingDay: number;
  dueDay: number;
  dueDate: string;
  personalTotal: number;
  thirdPartyTotal: number;
  statementTotal: number;
  thirdPartyPendingTotal: number;
  personalLines: CreditCardStatementLine[];
  thirdPartyLines: CreditCardStatementLine[];
};

export type RecurringEntry = {
  id: string;
  userId: string;
  accountId: string | null;
  categoryId: string;
  description: string;
  amount: number;
  type: EntryType;
  postingDay: number;
  startsOn: string;
  notes: string | null;
  isActive: boolean;
  createdAt: string;
  updatedAt: string;
  createdByUserId: string;
};

export type RecurringOccurrence = {
  id: string;
  recurringEntryId: string;
  year: number;
  month: number;
  dueDate: string;
  status: RecurringOccurrenceStatus;
  transactionId: string | null;
  accountId: string | null;
  type: EntryType;
  description: string;
  amount: number;
  categoryId: string;
  postingDay: number;
};

export type Transaction = {
  id: string;
  userId: string;
  accountId: string | null;
  creditCardId: string | null;
  thirdPartyId: string | null;
  categoryId: string;
  description: string;
  amount: number;
  type: EntryType;
  date: string;
  status: TransactionStatus;
  notes: string | null;
  createdAt: string;
  updatedAt: string;
  installmentNumber: number;
  installmentCount: number;
  installmentGroupId: string | null;
  createdByUserId: string;
  createdByName: string;
};

export type Health = {
  status: string;
  database: string;
  timestamp: string;
};

export type CreateAccountInput = {
  name: string;
  type: AccountType;
  initialBalance: number;
  agency?: string | null;
  accountNumber?: string | null;
};

export type CreateCategoryInput = {
  name: string;
  type: EntryType;
  color: string;
  icon: string;
};

export type UpdateCategoryInput = {
  name: string;
  color: string;
  icon: string;
  isActive: boolean;
};

export type UpdateAccountInput = {
  name: string;
  isActive: boolean;
  initialBalance?: number | null;
  agency?: string | null;
  accountNumber?: string | null;
};

export type CreateCreditCardInput = {
  name: string;
  color: string;
  limit: number;
  closingDay: number;
  dueDay: number;
};

export type UpdateCreditCardInput = {
  name: string;
  color: string;
  limit: number;
  closingDay: number;
  dueDay: number;
};

export type CreateTransactionInput = {
  accountId: string | null;
  creditCardId: string | null;
  categoryId: string;
  description: string;
  amount: number;
  type: EntryType;
  date: string;
  status: TransactionStatus;
  notes: string | null;
  installments: number;
  thirdPartyId: string | null;
  isFixed?: boolean;
  postingDay?: number | null;
};

export type UpdateRecurringEntryInput = {
  description: string;
  amount: number;
  categoryId: string;
  postingDay: number;
  notes: string | null;
  accountId?: string | null;
};

export type CreateThirdPartyInput = {
  name: string;
  defaultReceivingAccountId?: string | null;
};

export type ReceiveThirdPartyReceivableInput = {
  amount?: number | null;
  accountId?: string | null;
  receivedAt?: string | null;
};

export type SaveFamilyMemberInput = {
  name: string;
  email: string;
  relationship: Relationship;
  password?: string;
  passwordConfirmation?: string;
};
