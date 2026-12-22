import { useCallback, useMemo, useState } from 'react';
import { router } from 'expo-router';
import { StyleSheet, Text, View } from 'react-native';
import {
  listAccounts,
  listCategories,
  listCreditCards,
  listThirdParties,
  listTransactions,
} from '../../src/api/finance';
import { compareTransactionsByRecency, movementOrigin, signedAmount } from '../../src/balance';
import { AuthorName } from '../../src/components/AuthorName';
import { Button } from '../../src/components/Button';
import { MovementFilters, type MovementTypeFilter } from '../../src/components/MovementFilters';
import { Notice } from '../../src/components/Notice';
import { Screen } from '../../src/components/Screen';
import {
  formatDate,
  formatMoney,
  isTransactionInPeriod,
  resolveTransactionPeriodRange,
  type TransactionPeriodFilter,
} from '../../src/format';
import { useRemote } from '../../src/hooks/useRemote';
import { labelOf, transactionStatuses } from '../../src/labels';
import { colors } from '../../src/theme';

export default function TransactionsScreen() {
  const [typeFilter, setTypeFilter] = useState<MovementTypeFilter>('All');
  const [periodFilter, setPeriodFilter] = useState<TransactionPeriodFilter>('CurrentMonth');
  const [customStart, setCustomStart] = useState('');
  const [customEnd, setCustomEnd] = useState('');
  const load = useCallback(async () => {
    const [accounts, categories, cards, parties, transactions] = await Promise.all([
      listAccounts(),
      listCategories(),
      listCreditCards(),
      listThirdParties(),
      listTransactions(),
    ]);
    return { accounts, categories, cards, parties, transactions };
  }, []);
  const { data, error, loading, refreshing, refresh } = useRemote(load);
  const periodRange = useMemo(
    () => resolveTransactionPeriodRange(periodFilter, customStart, customEnd),
    [periodFilter, customStart, customEnd],
  );
  const transactions = [...(data?.transactions ?? [])]
    .filter((transaction) => typeFilter === 'All' || transaction.type === typeFilter)
    .filter((transaction) => {
      if (!periodRange) return periodFilter !== 'Custom';
      return isTransactionInPeriod(transaction.date, periodRange);
    })
    .sort(compareTransactionsByRecency);

  return (
    <Screen refreshing={refreshing} onRefresh={() => void refresh()}>
      <View style={styles.header}>
        <Text style={styles.title}>Movimentos</Text>
        <Text style={styles.subtitle}>
          {loading && !data ? 'Carregando movimentações...' : `${transactions.length} nesta lista`}
        </Text>
      </View>
      {error ? <Notice tone="error" message={error} /> : null}
      <Button label="Nova movimentação" onPress={() => router.push('/new-transaction')} />
      <Button
        label="Cadastrar categoria"
        variant="secondary"
        onPress={() => router.push('/new-category')}
      />
      <MovementFilters
        periodFilter={periodFilter}
        onPeriodChange={setPeriodFilter}
        customStart={customStart}
        customEnd={customEnd}
        onCustomStartChange={setCustomStart}
        onCustomEndChange={setCustomEnd}
        typeFilter={typeFilter}
        onTypeFilterChange={setTypeFilter}
      />
      {transactions.length === 0 && !loading ? (
        <Notice message="Nenhuma movimentação para este filtro." />
      ) : null}
      {transactions.map((transaction) => {
        const category = data?.categories.find((item) => item.id === transaction.categoryId);
        const origin = movementOrigin(
          transaction,
          data?.accounts ?? [],
          data?.cards ?? [],
          data?.parties ?? [],
        );
        const negative = transaction.type === 'Expense';
        const cancelled = transaction.status === 'Cancelled';
        return (
          <View key={transaction.id} style={styles.card}>
            <View style={styles.cardTop}>
              <Text style={[styles.description, cancelled ? styles.cancelled : null]}>
                {transaction.description}
              </Text>
              <Text style={[styles.amount, negative ? styles.expense : styles.income, cancelled ? styles.cancelled : null]}>
                {negative ? '−' : '+'}
                {formatMoney(Math.abs(signedAmount(transaction)))}
              </Text>
            </View>
            <Text style={styles.meta}>
              {category?.name ?? 'Categoria'} · {origin}
            </Text>
            <Text style={styles.meta}>
              {formatDate(transaction.date)} · {labelOf(transactionStatuses, transaction.status)}
            </Text>
            <AuthorName name={transaction.createdByName} />
            {transaction.notes ? <Text style={styles.notes}>{transaction.notes}</Text> : null}
          </View>
        );
      })}
    </Screen>
  );
}

const styles = StyleSheet.create({
  header: {
    gap: 4,
  },
  title: {
    color: colors.ink,
    fontSize: 32,
    fontWeight: '800',
  },
  subtitle: {
    color: colors.muted,
    fontSize: 15,
  },
  card: {
    backgroundColor: colors.surface,
    borderRadius: 18,
    borderWidth: 1,
    borderColor: colors.line,
    padding: 16,
    gap: 4,
  },
  cardTop: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    gap: 12,
  },
  description: {
    flex: 1,
    color: colors.ink,
    fontSize: 17,
    fontWeight: '800',
  },
  amount: {
    fontSize: 16,
    fontWeight: '800',
  },
  income: {
    color: colors.income,
  },
  expense: {
    color: colors.expense,
  },
  cancelled: {
    color: colors.muted,
    textDecorationLine: 'line-through',
  },
  meta: {
    color: colors.muted,
    fontSize: 14,
  },
  notes: {
    color: colors.ink,
    fontSize: 14,
    marginTop: 4,
  },
});
