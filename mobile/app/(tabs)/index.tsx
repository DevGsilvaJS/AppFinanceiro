import { useCallback } from 'react';
import { router } from 'expo-router';
import { StyleSheet, Text, View } from 'react-native';
import {
  getCreditCardStatement,
  listAccounts,
  listCategories,
  listCreditCards,
  listThirdParties,
  listTransactions,
} from '../../src/api/finance';
import { monthCashFlow, monthIncome, monthPersonalExpense } from '../../src/balance';
import { Button } from '../../src/components/Button';
import { HomeDashboardPager } from '../../src/components/HomeDashboardPager';
import { HomeTopMenu } from '../../src/components/HomeTopMenu';
import { Notice } from '../../src/components/Notice';
import { Screen } from '../../src/components/Screen';
import { useAuth } from '../../src/auth/AuthProvider';
import { formatMoney, monthKey } from '../../src/format';
import { useRemote } from '../../src/hooks/useRemote';
import { colors } from '../../src/theme';

const statementPeriod = new Date();

export default function HomeScreen() {
  const { user, signOut } = useAuth();
  const statementYear = statementPeriod.getFullYear();
  const statementMonth = statementPeriod.getMonth() + 1;
  const load = useCallback(async () => {
    const [cards, transactions, categories, accounts, parties] = await Promise.all([
      listCreditCards(),
      listTransactions(),
      listCategories(),
      listAccounts(),
      listThirdParties(),
    ]);
    const summaries = await Promise.all(
      cards.map(async (card) => ({
        card,
        statement: await getCreditCardStatement(card.id, statementYear, statementMonth),
      })),
    );
    return { cards, transactions, categories, accounts, parties, summaries };
  }, [statementMonth, statementYear]);
  const { data, error, refreshing, refresh } = useRemote(load);
  const currentMonth = monthKey(new Date().toISOString());
  const transactions = data?.transactions ?? [];
  const income = data ? monthIncome(transactions, currentMonth) : 0;
  const expense = data ? monthPersonalExpense(transactions, currentMonth) : 0;
  const cashFlow = data ? monthCashFlow(transactions, currentMonth) : 0;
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
      </View>

      <View style={styles.row}>
        <View style={styles.metric}>
          <Text style={styles.metricLabel}>Receitas</Text>
          <Text style={[styles.metricValue, styles.income]}>{formatMoney(income)}</Text>
        </View>
        <View style={styles.metric}>
          <Text style={styles.metricLabel}>Despesas</Text>
          <Text style={[styles.metricValue, styles.expense]}>{formatMoney(expense)}</Text>
        </View>
      </View>

      <HomeDashboardPager
        summaries={data?.summaries ?? []}
        transactions={transactions}
        categories={data?.categories ?? []}
        accounts={data?.accounts ?? []}
        cards={data?.cards ?? []}
        parties={data?.parties ?? []}
        year={statementYear}
        month={statementMonth}
      />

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
  actions: {
    gap: 10,
  },
});
