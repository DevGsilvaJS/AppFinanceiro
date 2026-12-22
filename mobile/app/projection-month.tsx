import { useCallback, useMemo, type ReactNode } from 'react';
import { Ionicons } from '@expo/vector-icons';
import { router, useLocalSearchParams } from 'expo-router';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { listCreditCards, listRecurringEntries, listTransactions } from '../src/api/finance';
import { Notice } from '../src/components/Notice';
import { Screen } from '../src/components/Screen';
import { formatDate, formatMoney, monthLabel } from '../src/format';
import { useRemote } from '../src/hooks/useRemote';
import { buildProjectionMonth, monthRef } from '../src/projection';
import { colors } from '../src/theme';

export default function ProjectionMonthScreen() {
  const params = useLocalSearchParams<{ year?: string | string[]; month?: string | string[] }>();
  const year = Number(Array.isArray(params.year) ? params.year[0] : params.year);
  const month = Number(Array.isArray(params.month) ? params.month[0] : params.month);
  const valid = Number.isFinite(year) && Number.isFinite(month) && month >= 1 && month <= 12;

  const load = useCallback(async () => {
    const [entries, transactions, cards] = await Promise.all([
      listRecurringEntries(),
      listTransactions(),
      listCreditCards(),
    ]);
    return { entries, transactions, cards };
  }, []);
  const { data, error, loading, refreshing, refresh } = useRemote(load);

  const projection = useMemo(() => {
    if (!data || !valid) return null;
    return buildProjectionMonth(monthRef(year, month), data.entries, data.transactions);
  }, [data, month, valid, year]);

  const cardsById = useMemo(
    () => new Map((data?.cards ?? []).map((card) => [card.id, card.name])),
    [data?.cards],
  );

  return (
    <Screen refreshing={refreshing} onRefresh={() => void refresh()}>
      <View style={styles.header}>
        <Pressable accessibilityRole="button" onPress={() => router.back()} hitSlop={8} style={styles.back}>
          <Ionicons name="chevron-back" size={18} color={colors.primary} />
          <Text style={styles.backText}>Projeção</Text>
        </Pressable>
        <Text style={styles.title}>{valid ? monthLabel(month, year) : 'Detalhe'}</Text>
        <Text style={styles.subtitle}>Receitas fixas menos suas despesas neste mês</Text>
      </View>
      {error ? <Notice tone="error" message={error} /> : null}
      {!valid ? <Notice tone="error" message="Mês inválido." /> : null}
      {loading && !data ? <Notice message="Carregando detalhes..." /> : null}

      {projection ? (
        <>
          <View style={styles.summary}>
            <SummaryRow label="Saldo previsto (receitas fixas − despesas)" value={projection.projectionNet} highlight signed />
            <SummaryRow label="Receitas fixas (ex.: salário)" value={projection.fixedIncome} income />
            <SummaryRow
              label="Suas despesas (fixos + lançado)"
              value={projection.expenseTotal}
            />
            <SummaryRow label="Despesas fixas" value={projection.fixedExpense} />
            <SummaryRow label="Despesas lançadas no mês" value={projection.launchedExpense} />
            <SummaryRow label="Parcelas no cartão (parte do lançado)" value={projection.installmentExpense} />
          </View>

          <Section title="Despesas fixas">
            {projection.fixedExpenseLines.length === 0 ? (
              <Notice message="Nenhuma despesa fixa neste mês." />
            ) : (
              projection.fixedExpenseLines.map((line) => (
                <LineRow key={line.entryId} title={line.description} amount={line.amount} />
              ))
            )}
          </Section>

          <Section title="Receitas fixas">
            {projection.fixedIncomeLines.length === 0 ? (
              <Notice message="Nenhuma receita fixa neste mês." />
            ) : (
              projection.fixedIncomeLines.map((line) => (
                <LineRow key={line.entryId} title={line.description} amount={line.amount} income />
              ))
            )}
          </Section>

          <Section title="Parcelas no mês">
            {projection.installmentLines.length === 0 ? (
              <Notice message="Nenhuma parcela de cartão neste mês." />
            ) : (
              projection.installmentLines.map((line) => (
                <LineRow
                  key={line.transactionId}
                  title={line.description}
                  amount={line.amount}
                  meta={`${formatDate(line.date)} · ${cardLabel(line, cardsById)}`}
                />
              ))
            )}
          </Section>

          <Section title="Despesas lançadas no mês">
            {projection.launchedExpenseLines.length === 0 ? (
              <Notice message="Nenhuma despesa lançada neste mês." />
            ) : (
              projection.launchedExpenseLines.map((line) => (
                <LineRow
                  key={line.transactionId}
                  title={line.description}
                  amount={line.amount}
                  meta={`${formatDate(line.date)} · ${cardLabel(line, cardsById)}`}
                />
              ))
            )}
          </Section>
        </>
      ) : null}
    </Screen>
  );
}

function cardLabel(
  line: { creditCardId: string | null; installmentNumber: number; installmentCount: number },
  cards: Map<string, string>,
) {
  if (line.creditCardId) {
    const parcel =
      line.installmentCount > 1 ? ` ${line.installmentNumber}/${line.installmentCount}` : '';
    return `${cards.get(line.creditCardId) ?? 'Cartão'}${parcel}`;
  }
  return 'Conta';
}

function SummaryRow({
  label,
  value,
  highlight,
  income: incomeRow,
  signed,
}: {
  label: string;
  value: number;
  highlight?: boolean;
  income?: boolean;
  signed?: boolean;
}) {
  const amountText = signed
    ? formatMoney(value)
    : incomeRow
      ? `+${formatMoney(value)}`
      : formatMoney(value);
  const toneStyle = highlight
    ? value < 0
      ? styles.expense
      : value > 0
        ? styles.income
        : null
    : incomeRow
      ? styles.income
      : !highlight
        ? styles.expense
        : null;

  return (
    <View style={styles.summaryRow}>
      <Text style={styles.summaryLabel}>{label}</Text>
      <Text
        style={[
          styles.summaryValue,
          highlight ? styles.summaryHighlight : null,
          toneStyle,
        ]}
      >
        {amountText}
      </Text>
    </View>
  );
}

function Section({ title, children }: { title: string; children: ReactNode }) {
  return (
    <>
      <Text style={styles.section}>{title}</Text>
      <View style={styles.sectionBody}>{children}</View>
    </>
  );
}

function LineRow({
  title,
  amount,
  meta,
  income,
}: {
  title: string;
  amount: number;
  meta?: string;
  income?: boolean;
}) {
  return (
    <View style={styles.line}>
      <View style={styles.lineText}>
        <Text style={styles.lineTitle}>{title}</Text>
        {meta ? <Text style={styles.lineMeta}>{meta}</Text> : null}
      </View>
      <Text style={[styles.lineAmount, income ? styles.income : styles.expense]}>{formatMoney(amount)}</Text>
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
  title: { color: colors.ink, fontSize: 30, fontWeight: '800' },
  subtitle: { color: colors.muted, fontSize: 15, lineHeight: 21 },
  summary: {
    backgroundColor: colors.surface,
    borderRadius: 16,
    borderWidth: 1,
    borderColor: colors.line,
    padding: 14,
    gap: 8,
  },
  summaryRow: { flexDirection: 'row', justifyContent: 'space-between', gap: 12 },
  summaryLabel: { flex: 1, color: colors.muted, fontSize: 14, fontWeight: '600' },
  summaryValue: { color: colors.ink, fontSize: 14, fontWeight: '800' },
  summaryHighlight: { color: colors.primary, fontSize: 16 },
  section: {
    color: colors.muted,
    fontSize: 12,
    fontWeight: '800',
    letterSpacing: 0.7,
    textTransform: 'uppercase',
    marginTop: 4,
  },
  sectionBody: { gap: 8 },
  line: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    gap: 12,
    backgroundColor: colors.surface,
    borderRadius: 14,
    borderWidth: 1,
    borderColor: colors.line,
    padding: 12,
  },
  lineText: { flex: 1, gap: 2 },
  lineTitle: { color: colors.ink, fontSize: 15, fontWeight: '800' },
  lineMeta: { color: colors.muted, fontSize: 13 },
  lineAmount: { fontSize: 15, fontWeight: '800' },
  income: { color: colors.income },
  expense: { color: colors.expense },
});