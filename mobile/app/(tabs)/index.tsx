import { useCallback } from 'react';
import { router } from 'expo-router';
import { StyleSheet, Text, View } from 'react-native';
import {
  listAccounts,
  listCategories,
  listCreditCards,
  listThirdParties,
  listTransactions,
} from '../../src/api/finance';
import { movementOrigin, monthCashFlow, monthIncome, monthPersonalExpense, signedAmount } from '../../src/balance';
import { AuthorName } from '../../src/components/AuthorName';
import { Button } from '../../src/components/Button';
import { HomeTopMenu } from '../../src/components/HomeTopMenu';
import { Notice } from '../../src/components/Notice';
import { Screen } from '../../src/components/Screen';
import { useAuth } from '../../src/auth/AuthProvider';
import { formatDate, formatMoney, monthKey } from '../../src/format';
import { useRemote } from '../../src/hooks/useRemote';
import { iconLabel, labelOf, transactionStatuses } from '../../src/labels';
import { colors } from '../../src/theme';

export default function HomeScreen() {
  const { user, signOut } = useAuth();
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
  const { data, error, refreshing, refresh } = useRemote(load);
  const currentMonth = monthKey(new Date().toISOString());
  const transactions = data?.transactions ?? [];
  const income = data ? monthIncome(transactions, currentMonth) : 0;
  const expense = data ? monthPersonalExpense(transactions, currentMonth) : 0;
  const cashFlow = data ? monthCashFlow(transactions, currentMonth) : 0;
  const recent = [...(data?.transactions ?? [])]
    .sort((left, right) => {
      const byDate = right.date.localeCompare(left.date);
      if (byDate !== 0) return byDate;
      return right.createdAt.localeCompare(left.createdAt);
    })
    .slice(0, 5);
  return (
    <Screen
      refreshing={refreshing}
      onRefresh={() => void refresh()}
      overlay={<HomeTopMenu />}
    >
      <View style={styles.header}>
        <Text style={styles.kicker}>MeuFinanceiro</Text>
        <Text style={styles.title}>Olá, {user?.name ?? 'cliente'}</Text>
      </View>

      {error ? <Notice tone="error" message={error} /> : null}

      <View style={styles.balanceCard}>
        <Text style={styles.balanceLabel}>Fluxo de caixa do mês</Text>
        <Text
          style={[
            styles.balanceValue,
            cashFlow < 0 ? styles.expense : cashFlow > 0 ? styles.incomeOnPrimary : null,
          ]}
        >
          {formatMoney(cashFlow)}
        </Text>
        <Text style={styles.balanceHint}>
          Receitas menos suas despesas. Despesas de terceiros no cartão não entram aqui.
        </Text>
      </View>

      <View style={styles.row}>
        <View style={styles.metric}>
          <Text style={styles.metricLabel}>Receitas do mês</Text>
          <Text style={[styles.metricValue, styles.income]}>{formatMoney(income)}</Text>
        </View>
        <View style={styles.metric}>
          <Text style={styles.metricLabel}>Suas despesas do mês</Text>
          <Text style={[styles.metricValue, styles.expense]}>{formatMoney(expense)}</Text>
        </View>
      </View>

      <View style={styles.sectionHeader}>
        <Text style={styles.sectionTitle}>Movimentos recentes</Text>
        <Text style={styles.sectionMeta}>{data?.transactions.length ?? 0}</Text>
      </View>

      {recent.length === 0 ? (
        <Notice message="Nenhuma movimentação ainda. Cadastre uma conta e uma categoria para começar." />
      ) : (
        recent.map((transaction) => {
          const category = data?.categories.find((item) => item.id === transaction.categoryId);
          const origin = movementOrigin(
            transaction,
            data?.accounts ?? [],
            data?.cards ?? [],
            data?.parties ?? [],
          );
          const negative = transaction.type === 'Expense';
          return (
            <View key={transaction.id} style={styles.item}>
              <View style={[styles.dot, { backgroundColor: category?.color ?? colors.primary }]} />
              <View style={styles.itemBody}>
                <Text style={styles.itemTitle}>{transaction.description}</Text>
                <Text style={styles.itemMeta}>
                  {category ? iconLabel(category.icon) : 'Categoria'} · {origin} ·{' '}
                  {formatDate(transaction.date)} · {labelOf(transactionStatuses, transaction.status)}
                </Text>
                <AuthorName name={transaction.createdByName} />
              </View>
              <Text style={[styles.itemAmount, negative ? styles.expense : styles.income]}>
                {negative ? '−' : '+'}
                {formatMoney(Math.abs(signedAmount(transaction)))}
              </Text>
            </View>
          );
        })
      )}

      <View style={styles.actions}>
        <Button label="Nova movimentação" onPress={() => router.push('/new-transaction')} />
        <Button label="Sair" variant="secondary" onPress={() => void signOut()} />
      </View>
    </Screen>
  );
}

const styles = StyleSheet.create({
  header: {
    gap: 4,
    paddingRight: 56,
  },
  kicker: {
    color: colors.primary,
    fontSize: 13,
    fontWeight: '800',
    letterSpacing: 0.4,
    textTransform: 'uppercase',
  },
  title: {
    color: colors.ink,
    fontSize: 32,
    fontWeight: '800',
  },
  balanceCard: {
    backgroundColor: colors.primary,
    borderRadius: 22,
    padding: 20,
    gap: 6,
  },
  balanceLabel: {
    color: '#D7EFE6',
    fontSize: 14,
    fontWeight: '700',
  },
  balanceValue: {
    color: '#FFFFFF',
    fontSize: 36,
    fontWeight: '800',
  },
  balanceHint: {
    color: '#D7EFE6',
    fontSize: 13,
    lineHeight: 18,
  },
  incomeOnPrimary: {
    color: '#E8FFF4',
  },
  row: {
    flexDirection: 'row',
    gap: 12,
  },
  metric: {
    flex: 1,
    backgroundColor: colors.surface,
    borderRadius: 18,
    borderWidth: 1,
    borderColor: colors.line,
    padding: 16,
    gap: 6,
  },
  metricLabel: {
    color: colors.muted,
    fontSize: 13,
    fontWeight: '700',
  },
  metricValue: {
    fontSize: 18,
    fontWeight: '800',
  },
  income: {
    color: colors.income,
  },
  expense: {
    color: colors.expense,
  },
  sectionHeader: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'baseline',
  },
  sectionTitle: {
    color: colors.ink,
    fontSize: 18,
    fontWeight: '800',
  },
  sectionMeta: {
    color: colors.muted,
    fontWeight: '700',
  },
  item: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 12,
    backgroundColor: colors.surface,
    borderRadius: 16,
    borderWidth: 1,
    borderColor: colors.line,
    padding: 14,
  },
  dot: {
    width: 12,
    height: 12,
    borderRadius: 6,
  },
  itemBody: {
    flex: 1,
    gap: 4,
  },
  itemTitle: {
    color: colors.ink,
    fontSize: 16,
    fontWeight: '700',
  },
  itemMeta: {
    color: colors.muted,
    fontSize: 13,
  },
  itemAmount: {
    fontSize: 15,
    fontWeight: '800',
  },
  actions: {
    gap: 10,
  },
});
