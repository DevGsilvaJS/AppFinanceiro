import { useCallback, useMemo } from 'react';
import { Ionicons } from '@expo/vector-icons';
import { router, useLocalSearchParams } from 'expo-router';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { listAccounts, listCategories, listTransactions } from '../src/api/finance';
import type { Transaction } from '../src/api/types';
import { accountBalance } from '../src/balance';
import { AuthorName } from '../src/components/AuthorName';
import { Notice } from '../src/components/Notice';
import { Screen } from '../src/components/Screen';
import { formatDate, formatMoney } from '../src/format';
import { useRemote } from '../src/hooks/useRemote';
import { labelOf, transactionStatuses } from '../src/labels';
import { colors } from '../src/theme';

function movementTotal(transactions: Transaction[], type: 'Income' | 'Expense') {
  return transactions
    .filter((item) => item.status === 'Completed' && item.type === type)
    .reduce((sum, item) => sum + item.amount, 0);
}

export default function AccountDetailScreen() {
  const params = useLocalSearchParams<{ accountId?: string | string[] }>();
  const accountId = Array.isArray(params.accountId) ? params.accountId[0] : params.accountId;

  const load = useCallback(async () => {
    const [accounts, categories, transactions] = await Promise.all([
      listAccounts(),
      listCategories(),
      listTransactions(),
    ]);
    return { accounts, categories, transactions };
  }, []);

  const { data, error, loading, refreshing, refresh } = useRemote(load);
  const account = data?.accounts.find((item) => item.id === accountId);
  const movements = useMemo(() => {
    if (!accountId || !data) return [];
    return data.transactions
      .filter((transaction) => transaction.accountId === accountId)
      .sort((left, right) => {
        const byDate = right.date.localeCompare(left.date);
        if (byDate !== 0) return byDate;
        return right.createdAt.localeCompare(left.createdAt);
      });
  }, [accountId, data]);

  const incomeTotal = useMemo(() => movementTotal(movements, 'Income'), [movements]);
  const expenseTotal = useMemo(() => movementTotal(movements, 'Expense'), [movements]);

  return (
    <Screen refreshing={refreshing} onRefresh={() => void refresh()}>
      <View style={styles.header}>
        <Pressable accessibilityRole="button" onPress={() => router.back()} hitSlop={8} style={styles.back}>
          <Ionicons name="chevron-back" size={18} color={colors.primary} />
          <Text style={styles.backText}>Contas</Text>
        </Pressable>
        <Text style={styles.title}>{account?.name ?? 'Conta corrente'}</Text>
        <Text style={styles.subtitle}>
          {loading && !data
            ? 'Carregando movimentações...'
            : account?.type === 'Checking' && account.agency && account.accountNumber
              ? `Ag. ${account.agency} · Cc ${account.accountNumber}`
              : 'Movimentações na conta'}
        </Text>
      </View>

      {error ? <Notice tone="error" message={error} /> : null}
      {!loading && accountId && !account ? (
        <Notice tone="error" message="Conta não encontrada." />
      ) : null}

      {account ? (
        <>
          <View style={styles.summary}>
            <Text style={styles.balanceLabel}>Saldo atual</Text>
            <Text style={styles.balance}>{formatMoney(accountBalance(account, data?.transactions ?? []))}</Text>
            <Text style={styles.meta}>Saldo inicial {formatMoney(account.initialBalance)}</Text>
            <View style={styles.totals}>
              <View style={styles.totalItem}>
                <Text style={styles.totalLabel}>Entrou</Text>
                <Text style={[styles.totalValue, styles.income]}>+{formatMoney(incomeTotal)}</Text>
              </View>
              <View style={styles.totalItem}>
                <Text style={styles.totalLabel}>Saiu</Text>
                <Text style={[styles.totalValue, styles.expense]}>−{formatMoney(expenseTotal)}</Text>
              </View>
            </View>
          </View>

          <Text style={styles.section}>Movimentações</Text>
          {movements.length === 0 && !loading ? (
            <Notice message="Nenhuma entrada ou saída nesta conta ainda." />
          ) : null}
          {movements.map((transaction) => {
            const category = data?.categories.find((item) => item.id === transaction.categoryId);
            const income = transaction.type === 'Income';
            const cancelled = transaction.status === 'Cancelled';
            const pending = transaction.status === 'Pending';
            return (
              <View key={transaction.id} style={styles.line}>
                <View style={styles.lineTop}>
                  <Text style={[styles.lineTitle, cancelled ? styles.mutedLine : null]}>
                    {transaction.description}
                  </Text>
                  <Text
                    style={[
                      styles.lineAmount,
                      income ? styles.income : styles.expense,
                      cancelled ? styles.mutedLine : null,
                    ]}
                  >
                    {income ? '+' : '−'}
                    {formatMoney(transaction.amount)}
                  </Text>
                </View>
                <Text style={styles.lineMeta}>
                  {category?.name ?? 'Categoria'} · {formatDate(transaction.date)} ·{' '}
                  {labelOf(transactionStatuses, transaction.status)}
                  {pending ? ' · ainda não entra no saldo' : ''}
                </Text>
                <AuthorName name={transaction.createdByName} />
                {transaction.notes ? <Text style={styles.notes}>{transaction.notes}</Text> : null}
              </View>
            );
          })}
        </>
      ) : null}
    </Screen>
  );
}

const styles = StyleSheet.create({
  header: { gap: 6 },
  back: {
    alignSelf: 'flex-start',
    flexDirection: 'row',
    alignItems: 'center',
    gap: 2,
    minHeight: 32,
  },
  backText: { color: colors.primary, fontSize: 15, fontWeight: '800' },
  title: { color: colors.ink, fontSize: 30, fontWeight: '800' },
  subtitle: { color: colors.muted, fontSize: 15, lineHeight: 21 },
  summary: {
    backgroundColor: colors.surface,
    borderRadius: 18,
    borderWidth: 1,
    borderColor: colors.line,
    padding: 16,
    gap: 6,
  },
  balanceLabel: { color: colors.muted, fontSize: 13, fontWeight: '700' },
  balance: { color: colors.ink, fontSize: 32, fontWeight: '800' },
  meta: { color: colors.muted, fontSize: 14 },
  totals: { flexDirection: 'row', gap: 12, marginTop: 8 },
  totalItem: { flex: 1, gap: 4 },
  totalLabel: { color: colors.muted, fontSize: 12, fontWeight: '700', textTransform: 'uppercase' },
  totalValue: { fontSize: 17, fontWeight: '800' },
  income: { color: colors.income },
  expense: { color: colors.expense },
  section: {
    color: colors.muted,
    fontSize: 12,
    fontWeight: '800',
    letterSpacing: 0.7,
    textTransform: 'uppercase',
    marginTop: 4,
  },
  line: {
    backgroundColor: colors.surface,
    borderRadius: 16,
    borderWidth: 1,
    borderColor: colors.line,
    padding: 14,
    gap: 4,
  },
  lineTop: { flexDirection: 'row', justifyContent: 'space-between', gap: 12, alignItems: 'flex-start' },
  lineTitle: { flex: 1, color: colors.ink, fontSize: 16, fontWeight: '700' },
  lineAmount: { fontSize: 15, fontWeight: '800' },
  lineMeta: { color: colors.muted, fontSize: 13 },
  notes: { color: colors.muted, fontSize: 13, lineHeight: 18 },
  mutedLine: { opacity: 0.45 },
});