import { useCallback, useMemo, useState } from 'react';
import { Ionicons } from '@expo/vector-icons';
import { router, useLocalSearchParams } from 'expo-router';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { errorMessage } from '../src/api/client';
import {
  getCreditCardStatement,
  listAccounts,
  listThirdParties,
  receiveThirdPartyReceivable,
  reactivateThirdPartyReceivable,
} from '../src/api/finance';
import type { CreditCardStatementLine, ThirdPartyReceivableStatus } from '../src/api/types';
import { Button } from '../src/components/Button';
import { ChoiceGroup } from '../src/components/ChoiceGroup';
import { Field } from '../src/components/Field';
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
  const [receiveModeByLine, setReceiveModeByLine] = useState<Record<string, 'full' | 'partial'>>({});
  const [partialAmountByLine, setPartialAmountByLine] = useState<Record<string, string>>({});
  const [accountByLine, setAccountByLine] = useState<Record<string, string>>({});
  const [actingId, setActingId] = useState<string | null>(null);
  const [actionError, setActionError] = useState<string | null>(null);

  const load = useCallback(async () => {
    if (!creditCardId) throw new Error('Cartão não informado.');
    const [statement, accounts, parties] = await Promise.all([
      getCreditCardStatement(creditCardId, year, month),
      listAccounts(),
      listThirdParties(),
    ]);
    return { statement, accounts, parties };
  }, [creditCardId, month, year]);

  const { data, error, loading, refreshing, refresh } = useRemote(load);
  const checkingAccounts = useMemo(
    () => (data?.accounts ?? []).filter((account) => account.isActive && account.type === 'Checking'),
    [data?.accounts],
  );
  const partyById = useMemo(
    () => new Map((data?.parties ?? []).map((party) => [party.id, party])),
    [data?.parties],
  );
  const accountById = useMemo(
    () => new Map((data?.accounts ?? []).map((account) => [account.id, account])),
    [data?.accounts],
  );

  function shiftMonth(delta: number) {
    const date = new Date(Date.UTC(year, month - 1 + delta, 1));
    setYear(date.getUTCFullYear());
    setMonth(date.getUTCMonth() + 1);
  }

  async function receive(line: CreditCardStatementLine) {
    if (!line.receivable) return;
    const mode = receiveModeByLine[line.transactionId] ?? 'full';
    const party = line.thirdPartyId ? partyById.get(line.thirdPartyId) : null;
    const defaultAccount = party?.defaultReceivingAccountId ?? '';
    const needsAccountPicker = !defaultAccount;
    const accountId = needsAccountPicker
      ? accountByLine[line.transactionId] || checkingAccounts[0]?.id || ''
      : defaultAccount;

    if (needsAccountPicker && !accountId) {
      setActionError('Cadastre uma conta corrente ou defina a conta padrão no terceiro.');
      return;
    }

    let amount: number | null = null;
    if (mode === 'partial') {
      const raw = (partialAmountByLine[line.transactionId] ?? '').replace(',', '.').trim();
      const parsed = Number(raw);
      if (!raw || Number.isNaN(parsed) || parsed <= 0) {
        setActionError('Informe o valor parcial recebido.');
        return;
      }
      amount = parsed;
    }

    setActingId(line.receivable.id);
    setActionError(null);
    try {
      await receiveThirdPartyReceivable(line.receivable.id, {
        amount,
        accountId: needsAccountPicker ? accountId : null,
      });
      await refresh();
    } catch (caught) {
      setActionError(errorMessage(caught));
    } finally {
      setActingId(null);
    }
  }

  async function reactivate(line: CreditCardStatementLine) {
    if (!line.receivable) return;
    setActingId(line.receivable.id);
    setActionError(null);
    try {
      await reactivateThirdPartyReceivable(line.receivable.id);
      await refresh();
    } catch (caught) {
      setActionError(errorMessage(caught));
    } finally {
      setActingId(null);
    }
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
      {actionError ? <Notice tone="error" message={actionError} /> : null}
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
            <SummaryItem label="Total da fatura" value={formatMoney(statement.statementTotal)} highlight />
            <SummaryItem label="A receber de terceiros" value={formatMoney(statement.thirdPartyPendingTotal)} />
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
              const mode = receiveModeByLine[line.transactionId] ?? 'full';
              const party = line.thirdPartyId ? partyById.get(line.thirdPartyId) : null;
              const needsAccount = !party?.defaultReceivingAccountId;
              const canReceive =
                receivable && receivable.status !== 'Received' && receivable.remaining > 0;
              const canReactivate =
                receivable &&
                (receivable.status === 'Received' || receivable.status === 'PartiallyReceived');

              return (
                <View key={line.transactionId} style={styles.lineCard}>
                  <LineHeader line={line} />
                  {receivable ? (
                    <>
                      <Text style={styles.status}>
                        {statusLabel(receivable.status)} · recebido {formatMoney(receivable.amountReceived)} de{' '}
                        {formatMoney(receivable.amountDue)}
                      </Text>
                      {receivable.payments.map((payment) => {
                        const account = accountById.get(payment.accountId);
                        return (
                          <Text key={payment.id} style={styles.payment}>
                            Pago {formatMoney(payment.amount)} em {formatDate(payment.receivedAt)}
                            {account ? ` · ${account.name}` : ''}
                          </Text>
                        );
                      })}
                      {canReceive ? (
                        <View style={styles.receiveBox}>
                          <ChoiceGroup
                            label="Tipo de recebimento"
                            value={mode}
                            onChange={(value) =>
                              setReceiveModeByLine((current) => ({
                                ...current,
                                [line.transactionId]: value as 'full' | 'partial',
                              }))
                            }
                            options={[
                              { value: 'full', label: 'Integral' },
                              { value: 'partial', label: 'Parcial' },
                            ]}
                          />
                          {mode === 'partial' ? (
                            <Field
                              label="Valor recebido"
                              value={partialAmountByLine[line.transactionId] ?? ''}
                              onChangeText={(text) =>
                                setPartialAmountByLine((current) => ({
                                  ...current,
                                  [line.transactionId]: text,
                                }))
                              }
                              keyboardType="decimal-pad"
                              placeholder={formatMoney(receivable.remaining)}
                            />
                          ) : null}
                          {needsAccount ? (
                            <ChoiceGroup
                              label="Conta corrente"
                              value={accountByLine[line.transactionId] || checkingAccounts[0]?.id || ''}
                              onChange={(value) =>
                                setAccountByLine((current) => ({ ...current, [line.transactionId]: value }))
                              }
                              options={checkingAccounts.map((account) => ({
                                value: account.id,
                                label: account.name,
                              }))}
                            />
                          ) : (
                            <Notice message={`Recebimento na conta padrão de ${party?.name ?? 'terceiro'}.`} />
                          )}
                          <Button
                            label={
                              actingId === receivable.id
                                ? 'Registrando...'
                                : mode === 'full'
                                  ? `Receber ${formatMoney(receivable.remaining)}`
                                  : 'Registrar recebimento parcial'
                            }
                            disabled={actingId === receivable.id}
                            onPress={() => void receive(line)}
                          />
                        </View>
                      ) : null}
                      {canReactivate ? (
                        <Button
                          label={actingId === receivable.id ? 'Aguarde...' : 'Reativar recebimentos'}
                          variant="secondary"
                          disabled={actingId === receivable.id}
                          onPress={() => void reactivate(line)}
                        />
                      ) : null}
                    </>
                  ) : null}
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
}: {
  label: string;
  value: string;
  highlight?: boolean;
}) {
  return (
    <View style={styles.summaryItem}>
      <Text style={styles.summaryLabel}>{label}</Text>
      <Text style={[styles.summaryValue, highlight ? styles.summaryHighlight : null]}>{value}</Text>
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
          {line.thirdPartyName ? ` · ${line.thirdPartyName}` : ''}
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
    padding: 14,
    gap: 8,
  },
  lineTop: { flexDirection: 'row', justifyContent: 'space-between', gap: 12 },
  lineText: { flex: 1, gap: 2 },
  lineTitle: { color: colors.ink, fontSize: 16, fontWeight: '800' },
  lineMeta: { color: colors.muted, fontSize: 13, lineHeight: 18 },
  lineAmount: { color: colors.expense, fontSize: 15, fontWeight: '800' },
  status: { color: colors.ink, fontSize: 13, fontWeight: '700' },
  payment: { color: colors.muted, fontSize: 13, lineHeight: 18 },
  receiveBox: { gap: 8, marginTop: 4 },
});