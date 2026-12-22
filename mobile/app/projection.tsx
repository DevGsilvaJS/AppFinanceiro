import { useCallback, useMemo } from 'react';
import { Ionicons } from '@expo/vector-icons';
import { router } from 'expo-router';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { listRecurringEntries, listTransactions } from '../src/api/finance';
import { Notice } from '../src/components/Notice';
import { Screen } from '../src/components/Screen';
import { formatMoney, monthLabel } from '../src/format';
import { useRemote } from '../src/hooks/useRemote';
import { buildProjection } from '../src/projection';
import { colors } from '../src/theme';

export default function ProjectionScreen() {
  const load = useCallback(async () => {
    const [entries, transactions] = await Promise.all([listRecurringEntries(), listTransactions()]);
    return { entries, transactions };
  }, []);
  const { data, error, loading, refreshing, refresh } = useRemote(load);

  const months = useMemo(() => {
    if (!data) return [];
    return buildProjection(data.entries, data.transactions);
  }, [data]);

  return (
    <Screen refreshing={refreshing} onRefresh={() => void refresh()}>
      <View style={styles.header}>
        <Pressable accessibilityRole="button" onPress={() => router.back()} hitSlop={8} style={styles.back}>
          <Ionicons name="chevron-back" size={18} color={colors.primary} />
          <Text style={styles.backText}>Início</Text>
        </Pressable>
        <Text style={styles.title}>Projeção</Text>
        <Text style={styles.subtitle}>
          {loading && !data
            ? 'Carregando compromissos...'
            : 'Mês a mês: receitas fixas − suas despesas (fixas + lançadas)'}
        </Text>
      </View>
      {error ? <Notice tone="error" message={error} /> : null}
      <Notice message="Saldo = receitas fixas (ex.: salário) menos despesas fixas e tudo que você lançou no mês, sem despesas de terceiros no cartão." />

      {months.length === 0 && !loading ? <Notice message="Nenhum dado para projetar ainda." /> : null}
      {months.map((month) => (
        <Pressable
          key={month.key}
          accessibilityRole="button"
          style={styles.card}
          onPress={() =>
            router.push({
              pathname: '/projection-month',
              params: { year: String(month.year), month: String(month.month) },
            })
          }
        >
          <View style={styles.cardTop}>
            <Text style={styles.cardTitle}>{monthLabel(month.month, month.year)}</Text>
            <Ionicons name="chevron-forward" size={18} color={colors.muted} />
          </View>
          <View style={styles.metrics}>
            <Metric
              label="Saldo previsto"
              value={formatMoney(month.projectionNet)}
              tone={month.projectionNet < 0 ? 'expense' : month.projectionNet > 0 ? 'income' : 'neutral'}
            />
            <Metric label="Suas despesas" value={formatMoney(month.expenseTotal)} tone="neutral" />
          </View>
          <Text style={styles.cardMeta}>
            Receitas fixas {formatMoney(month.fixedIncome)} · Fixos {formatMoney(month.fixedExpense)} · Lançado{' '}
            {formatMoney(month.launchedExpense)}
            {month.installmentExpense > 0 ? ` · Parcelas ${formatMoney(month.installmentExpense)}` : ''}
          </Text>
        </Pressable>
      ))}
    </Screen>
  );
}

function Metric({
  label,
  value,
  tone,
}: {
  label: string;
  value: string;
  tone: 'income' | 'expense' | 'neutral';
}) {
  return (
    <View style={styles.metric}>
      <Text style={styles.metricLabel}>{label}</Text>
      <Text
        style={[
          styles.metricValue,
          tone === 'income' ? styles.income : tone === 'expense' ? styles.expense : null,
        ]}
      >
        {value}
      </Text>
    </View>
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
  title: { color: colors.ink, fontSize: 32, fontWeight: '800' },
  subtitle: { color: colors.muted, fontSize: 15, lineHeight: 21 },
  card: {
    backgroundColor: colors.surface,
    borderRadius: 18,
    borderWidth: 1,
    borderColor: colors.line,
    padding: 16,
    gap: 10,
  },
  cardTop: { flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center' },
  cardTitle: { color: colors.ink, fontSize: 18, fontWeight: '800' },
  metrics: { flexDirection: 'row', gap: 12 },
  metric: { flex: 1, gap: 4 },
  metricLabel: { color: colors.muted, fontSize: 12, fontWeight: '800', textTransform: 'uppercase' },
  metricValue: { color: colors.ink, fontSize: 20, fontWeight: '800' },
  income: { color: colors.income },
  expense: { color: colors.expense },
  cardMeta: { color: colors.muted, fontSize: 13, lineHeight: 18 },
});