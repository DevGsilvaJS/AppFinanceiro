import { StyleSheet, Text, View } from 'react-native';
import type { Account, Category, CreditCard, ThirdParty, Transaction } from '../api/types';
import { movementDetailLines } from '../balance';
import { formatDate } from '../format';
import { labelOf, transactionStatuses } from '../labels';
import { colors } from '../theme';
import { AuthorName } from './AuthorName';

type Props = {
  transaction: Transaction;
  category: Category | undefined;
  accounts: Pick<Account, 'id' | 'name' | 'type' | 'agency' | 'accountNumber'>[];
  cards: Pick<CreditCard, 'id' | 'name'>[];
  parties?: Pick<ThirdParty, 'id' | 'name'>[];
  compactDate?: boolean;
};

export function MovementSummaryLines({
  transaction,
  category,
  accounts,
  cards,
  parties = [],
  compactDate = false,
}: Props) {
  const lines = movementDetailLines(
    transaction,
    category?.name ?? 'Categoria',
    accounts,
    cards,
    parties,
  );

  return (
    <View style={styles.wrap}>
      {lines.map((line) => (
        <Text key={line} style={styles.meta}>
          {line}
        </Text>
      ))}
      <Text style={styles.meta}>Data: {formatDate(transaction.date)}</Text>
      {compactDate ? null : (
        <Text style={styles.meta}>Status: {labelOf(transactionStatuses, transaction.status)}</Text>
      )}
      <AuthorName name={transaction.createdByName} />
    </View>
  );
}

const styles = StyleSheet.create({
  wrap: {
    gap: 2,
  },
  meta: {
    color: colors.muted,
    fontSize: 13,
    lineHeight: 18,
  },
});