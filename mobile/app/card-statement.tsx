import { useCallback, useState } from 'react';
import { Ionicons } from '@expo/vector-icons';
import { router, useLocalSearchParams } from 'expo-router';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { getCreditCardStatement } from '../src/api/finance';
import type {
  CreditCardStatementLine,
  CreditCardStatementReceivable,
  ThirdPartyReceivableStatus,
} from '../src/api/types';
import { Button } from '../src/components/Button';
import { Notice } from '../src/components/Notice';
import { Screen } from '../src/components/Screen';
import { formatDate, formatMoney, monthLabel } from '../src/format';
import { useRemote } from '../src/hooks/useRemote';
import { colors } from '../src/theme';

const now = new Date();

function statusLabel(status: ThirdPartyReceivableStatus) {
  if (status === 'Received') return 'Recebido';
  if (status === 'PartiallyReceived') return 'Recebido parcial';
  return 'Pendente';
}

export default function CardStatementScreen() {
  const params = useLocalSearchParams<{ creditCardId?: string | string[] }>();
  const creditCardId = Array.isArray(params.creditCardId) ? params.creditCardId[0] : params.creditCardId;
  const [year, setYear] = useState(now.getFullYear());
  const [month, setMonth] = useState(now.getMonth() + 1);

  const load = useCallback(async () => {
    if (!creditCardId) throw new Error('Cartão não informado.');
    const statement = await getCreditCardStatement(creditCardId, year, month);
    return { statement };
  }, [creditCardId, month, year]);

  const { data, error, loading, refreshing, refresh } = useRemote(load);

  function shiftMonth(delta: number) {
    const date = new Date(Date.UTC(year, month - 1 + delta, 1));
    setYear(date.getUTCFullYear());
    setMonth(date.getUTCMonth() + 1);
  }

  function openThirdPartyDetail(line: CreditCardStatementLine) {
    if (!creditCardId) return;
    router.push({
      pathname: '/third-party-receivable-detail',
      params: {
        creditCardId,
        transactionId: line.transactionId,
        year: String(year),
        month: String(month),
      },
    });
  }

  const statement = data?.statement;

  return (
    <Screen refreshing={refreshing} onRefresh={() => void refresh()}>
      <View style={styles.header}>
        <Pressable accessibilityRole="button" onPress={() => router.back()} hitSlop={8} style={styles.back}>
          <Ionicons name="chevron-back" size={18} color={colors.primary} />
          <Text style={styles.backText}>Cartões</Text>
        </Pressable>
        <Text style={styles.title}>{statement?.creditCardName ?? 'Demonstrativo'}</Text>
        <Text style={styles.subtitle}>
          {loading && !data ? 'Carregando fatura...' : 'Despesas pessoais e de terceiros neste mês de fatura'}
        </Text>
      </View>
      {error ? <Notice tone="error" message={error} /> : null}
      {!creditCardId ? <Notice tone="error" message="Cartão não informado." /> : null}

      {statement ? (
        <>
          <View style={styles.periodRow}>
            <Pressable accessibilityRole="button" onPress={() => shiftMonth(-1)} hitSlop={8}>
              <Ionicons name="chevron-back" size={22} color={colors.primary} />
            </Pressable>
            <Text style={styles.period}>{monthLabel(month, year)}</Text>
            <Pressable accessibilityRole="button" onPress={() => shiftMonth(1)} hitSlop={8}>
              <Ionicons name="chevron-forward" size={22} color={colors.primary} />
            </Pressable>
          </View>
          <Text style={styles.meta}>
            Fecha dia {statement.closingDay} · Vence {formatDate(statement.dueDate)}
          </Text>
          <View style={styles.summary}>
            <SummaryItem label="Suas despesas" value={formatMoney(statement.personalTotal)} />
            <SummaryItem label="Terceiros na fatura" value={formatMoney(statement.thirdPartyTotal)} />
            <SummaryItem
              label="Recebidos de terceiros"
              value={formatMoney(
                statement.thirdPartyLines.reduce(
                  (sum, line) => sum + (line.receivable?.amountReceived ?? 0),
                  0,
                ),
              )}
              positive
            />
            <SummaryItem label="A receber de terceiros" value={formatMoney(statement.thirdPartyPendingTotal)} />
            <SummaryItem label="Total da fatura" value={formatMoney(statement.statementTotal)} highlight />
          </View>
          <Button
            label="Nova despesa neste cartão"
            variant="secondary"
            onPress={() => router.push({ pathname: '/new-transaction', params: { creditCardId } })}
          />

          <Text style={styles.section}>Suas despesas</Text>
          {statement.personalLines.length === 0 ? (
            <Notice message="Nenhuma despesa pessoal neste mês." />
          ) : (
            statement.personalLines.map((line) => <PersonalLine key={line.transactionId} line={line} />)
          )}

          <Text style={styles.section}>Despesas de terceiros</Text>
          {statement.thirdPartyLines.length === 0 ? (
            <Notice message="Nenhuma despesa de terceiros neste mês." />
          ) : (
            statement.thirdPartyLines.map((line) => {
              const receivable = line.receivable;

              return (
                <View key={line.transactionId} style={styles.lineCard}>
                  <LineHeader line={line} />
                  {receivable ? <ReceivableSummary receivable={receivable} /> : null}
                  <Pressable
                    accessibilityRole="button"
                    onPress={() => openThirdPartyDetail(line)}
                    style={styles.detailButton}
                  >
                    <Text style={styles.detailLink}>Ver detalhamento</Text>
                    <Ionicons name="chevron-forward" size={16} color={colors.primary} />
                  </Pressable>
                </View>
              );
            })
          )}
        </>
      ) : null}
    </Screen>
  );
}

function SummaryItem({
  label,
  value,
  highlight,
  positive,
}: {
  label: string;
  value: string;
  highlight?: boolean;
  positive?: boolean;
}) {
  return (
    <View style={styles.summaryItem}>
      <Text style={styles.summaryLabel}>{label}</Text>
      <Text
        style={[
          styles.summaryValue,
          highlight ? styles.summaryHighlight : null,
          positive ? styles.summaryPositive : null,
        ]}
      >
        {value}
      </Text>
    </View>
  );
}

function PersonalLine({ line }: { line: CreditCardStatementLine }) {
  return (
    <View style={styles.lineCard}>
      <LineHeader line={line} />
    </View>
  );
}

function receivableBadgeStyle(status: ThirdPartyReceivableStatus) {
  if (status === 'Received') return styles.badgeReceived;
  if (status === 'PartiallyReceived') return styles.badgePartial;
  return styles.badgePending;
}

function ReceivableSummary({ receivable }: { receivable: CreditCardStatementReceivable }) {
  return (
    <View style={styles.receivableBlock}>
      <View style={[styles.statusBadge, receivableBadgeStyle(receivable.status)]}>
        <Text style={styles.statusBadgeText}>{statusLabel(receivable.status)}</Text>
      </View>
      <View style={styles.receivableMetrics}>
        <ReceivableMetric label="Recebido" value={formatMoney(receivable.amountReceived)} positive />
        <ReceivableMetric label="Valor" value={formatMoney(receivable.amountDue)} />
        {receivable.remaining > 0 ? (
          <ReceivableMetric label="A receber" value={formatMoney(receivable.remaining)} danger />
        ) : null}
      </View>
    </View>
  );
}

function ReceivableMetric({
  label,
  value,
  positive,
  danger,
}: {
  label: string;
  value: string;
  positive?: boolean;
  danger?: boolean;
}) {
  return (
    <View style={styles.receivableMetric}>
      <Text style={styles.receivableMetricLabel}>{label}</Text>
      <Text
        style={[
          styles.receivableMetricValue,
          positive ? styles.receivableMetricPositive : null,
          danger ? styles.receivableMetricDanger : null,
        ]}
      >
        {value}
      </Text>
    </View>
  );
}

function LineHeader({ line }: { line: CreditCardStatementLine }) {
  const installment =
    line.installmentCount > 1 ? ` · ${line.installmentNumber}/${line.installmentCount}` : '';
  return (
    <View style={styles.lineTop}>
      <View style={styles.lineText}>
        <Text style={styles.lineTitle}>{line.description}</Text>
        <Text style={styles.lineMeta}>
          {formatDate(line.date)}
          {installment}
          {line.thirdPartyName ? (
            <>
              {' · '}
              <Text style={styles.lineMetaThirdParty}>{line.thirdPartyName}</Text>
            </>
          ) : null}
        </Text>
      </View>
      <Text style={styles.lineAmount}>{formatMoney(line.amount)}</Text>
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
  periodRow: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    marginTop: 4,
  },
  period: { color: colors.ink, fontSize: 18, fontWeight: '800' },
  meta: { color: colors.muted, fontSize: 14 },
  summary: {
    backgroundColor: colors.surface,
    borderRadius: 16,
    borderWidth: 1,
    borderColor: colors.line,
    padding: 14,
    gap: 8,
  },
  summaryItem: { flexDirection: 'row', justifyContent: 'space-between', gap: 12 },
  summaryLabel: { color: colors.muted, fontSize: 14, fontWeight: '700' },
  summaryValue: { color: colors.ink, fontSize: 14, fontWeight: '800' },
  summaryHighlight: { color: colors.primary },
  summaryPositive: { color: colors.income },
  section: {
    color: colors.muted,
    fontSize: 12,
    fontWeight: '800',
    letterSpacing: 0.7,
    textTransform: 'uppercase',
    marginTop: 4,
  },
  lineCard: {
    backgroundColor: colors.surface,
    borderRadius: 16,
    borderWidth: 1,
    borderColor: colors.line,
    padding: 16,
    gap: 14,
  },
  lineTop: { flexDirection: 'row', justifyContent: 'space-between', gap: 12 },
  lineText: { flex: 1, gap: 4 },
  lineTitle: { color: colors.ink, fontSize: 16, fontWeight: '800', lineHeight: 22 },
  lineMeta: { color: colors.muted, fontSize: 13, lineHeight: 20 },
  lineMetaThirdParty: { fontWeight: '800', color: colors.ink },
  lineAmount: { color: colors.expense, fontSize: 15, fontWeight: '800' },
  receivableBlock: {
    gap: 12,
    paddingTop: 2,
  },
  statusBadge: {
    alignSelf: 'flex-start',
    borderRadius: 999,
    paddingHorizontal: 12,
    paddingVertical: 6,
  },
  badgePending: {
    backgroundColor: '#F4EFE6',
  },
  badgePartial: {
    backgroundColor: colors.chip,
  },
  badgeReceived: {
    backgroundColor: '#E4F2EC',
  },
  statusBadgeText: {
    color: colors.ink,
    fontSize: 13,
    fontWeight: '800',
  },
  receivableMetrics: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    gap: 8,
  },
  receivableMetric: {
    flexGrow: 1,
    flexBasis: '30%',
    minWidth: 96,
    backgroundColor: colors.background,
    borderRadius: 12,
    paddingHorizontal: 12,
    paddingVertical: 10,
    gap: 4,
  },
  receivableMetricLabel: {
    color: colors.muted,
    fontSize: 11,
    fontWeight: '800',
    letterSpacing: 0.3,
    textTransform: 'uppercase',
  },
  receivableMetricValue: {
    color: colors.ink,
    fontSize: 14,
    fontWeight: '800',
  },
  receivableMetricPositive: {
    color: colors.income,
  },
  receivableMetricDanger: {
    color: colors.expense,
  },
  detailButton: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    marginTop: 2,
    paddingTop: 14,
    borderTopWidth: 1,
    borderTopColor: colors.line,
  },
  detailLink: {
    color: colors.primary,
    fontSize: 14,
    fontWeight: '800',
  },
});