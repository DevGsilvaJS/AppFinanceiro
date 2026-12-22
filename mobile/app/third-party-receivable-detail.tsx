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
import type { ThirdPartyReceivableStatus } from '../src/api/types';
import { Button } from '../src/components/Button';
import { ChoiceGroup } from '../src/components/ChoiceGroup';
import { Field } from '../src/components/Field';
import { Notice } from '../src/components/Notice';
import { Screen } from '../src/components/Screen';
import { formatDate, formatMoney } from '../src/format';
import { useRemote } from '../src/hooks/useRemote';
import { colors } from '../src/theme';

function statusLabel(status: ThirdPartyReceivableStatus) {
  if (status === 'Received') return 'Recebido';
  if (status === 'PartiallyReceived') return 'Recebido parcial';
  return 'Pendente';
}

export default function ThirdPartyReceivableDetailScreen() {
  const params = useLocalSearchParams<{
    creditCardId?: string | string[];
    transactionId?: string | string[];
    year?: string | string[];
    month?: string | string[];
  }>();
  const creditCardId = Array.isArray(params.creditCardId) ? params.creditCardId[0] : params.creditCardId;
  const transactionId = Array.isArray(params.transactionId) ? params.transactionId[0] : params.transactionId;
  const year = Number(Array.isArray(params.year) ? params.year[0] : params.year);
  const month = Number(Array.isArray(params.month) ? params.month[0] : params.month);

  const load = useCallback(async () => {
    if (!creditCardId || !transactionId || !year || !month) {
      throw new Error('Dados da despesa não informados.');
    }
    const [statement, accounts, parties] = await Promise.all([
      getCreditCardStatement(creditCardId, year, month),
      listAccounts(),
      listThirdParties(),
    ]);
    const line =
      statement.thirdPartyLines.find((item) => item.transactionId === transactionId) ?? null;
    if (!line) throw new Error('Despesa de terceiro não encontrada nesta fatura.');
    return { statement, accounts, parties, line };
  }, [creditCardId, month, transactionId, year]);

  const { data, error, loading, refreshing, refresh } = useRemote(load);
  const line = data?.line;
  const receivable = line?.receivable;
  const party = line?.thirdPartyId
    ? data?.parties.find((item) => item.id === line.thirdPartyId)
    : null;

  const checkingAccounts = useMemo(
    () => (data?.accounts ?? []).filter((account) => account.isActive && account.type === 'Checking'),
    [data?.accounts],
  );
  const accountById = useMemo(
    () => new Map((data?.accounts ?? []).map((account) => [account.id, account])),
    [data?.accounts],
  );

  const [receiveMode, setReceiveMode] = useState<'full' | 'partial'>('full');
  const [partialAmount, setPartialAmount] = useState('');
  const [accountId, setAccountId] = useState('');
  const [acting, setActing] = useState(false);
  const [actionError, setActionError] = useState<string | null>(null);

  const needsAccount = !party?.defaultReceivingAccountId;
  const selectedAccount = accountId || checkingAccounts[0]?.id || '';
  const canReceive = receivable && receivable.status !== 'Received' && receivable.remaining > 0;
  const canReactivate =
    receivable && (receivable.status === 'Received' || receivable.status === 'PartiallyReceived');

  async function receive() {
    if (!receivable || !line) return;
    const defaultAccount = party?.defaultReceivingAccountId ?? '';
    const targetAccount = needsAccount ? selectedAccount : defaultAccount;

    if (needsAccount && !targetAccount) {
      setActionError('Cadastre uma conta corrente ou defina a conta padrão no terceiro.');
      return;
    }

    let amount: number | null = null;
    if (receiveMode === 'partial') {
      const raw = partialAmount.replace(',', '.').trim();
      const parsed = Number(raw);
      if (!raw || Number.isNaN(parsed) || parsed <= 0) {
        setActionError('Informe o valor parcial recebido.');
        return;
      }
      amount = parsed;
    }

    setActing(true);
    setActionError(null);
    try {
      await receiveThirdPartyReceivable(receivable.id, {
        amount,
        accountId: needsAccount ? targetAccount : null,
      });
      setPartialAmount('');
      await refresh();
    } catch (caught) {
      setActionError(errorMessage(caught));
    } finally {
      setActing(false);
    }
  }

  async function reactivate() {
    if (!receivable) return;
    setActing(true);
    setActionError(null);
    try {
      await reactivateThirdPartyReceivable(receivable.id);
      await refresh();
    } catch (caught) {
      setActionError(errorMessage(caught));
    } finally {
      setActing(false);
    }
  }

  const installment =
    line && line.installmentCount > 1 ? ` · ${line.installmentNumber}/${line.installmentCount}` : '';

  return (
    <Screen refreshing={refreshing} onRefresh={() => void refresh()}>
      <View style={styles.header}>
        <Pressable
          accessibilityRole="button"
          onPress={() => router.back()}
          hitSlop={8}
          style={styles.back}
        >
          <Ionicons name="chevron-back" size={18} color={colors.primary} />
          <Text style={styles.backText}>Fatura</Text>
        </Pressable>
        <Text style={styles.title}>Detalhamento</Text>
        <Text style={styles.subtitle}>
          {loading && !data ? 'Carregando...' : data?.statement.creditCardName ?? 'Despesa de terceiro'}
        </Text>
      </View>

      {error ? <Notice tone="error" message={error} /> : null}
      {actionError ? <Notice tone="error" message={actionError} /> : null}

      {line ? (
        <>
          <View style={styles.purchaseCard}>
            {line.thirdPartyName ? (
              <Text style={styles.partyKicker}>{line.thirdPartyName}</Text>
            ) : null}
            <Text style={styles.purchaseTitle}>{line.description}</Text>
            <Text style={styles.purchaseMeta}>
              Compra em {formatDate(line.date)}
              {installment}
            </Text>
            <View style={styles.purchaseAmountRow}>
              <Text style={styles.purchaseAmountLabel}>Valor da parcela</Text>
              <Text style={styles.purchaseAmount}>{formatMoney(line.amount)}</Text>
            </View>
          </View>

          {receivable ? (
            <>
              <View style={styles.summary}>
                <SummaryRow label="Situação" value={statusLabel(receivable.status)} />
                <View style={styles.summaryDivider} />
                <SummaryRow label="Valor da despesa" value={formatMoney(receivable.amountDue)} />
                <View style={styles.summaryDivider} />
                <SummaryRow label="Total recebido" value={formatMoney(receivable.amountReceived)} highlight />
                <View style={styles.summaryDivider} />
                <SummaryRow
                  label="A receber"
                  value={formatMoney(receivable.remaining)}
                  danger={receivable.remaining > 0}
                  emphasize={receivable.remaining > 0}
                />
              </View>

              <Text style={styles.section}>Recebimentos</Text>
              {receivable.payments.length === 0 ? (
                <Notice message="Nenhum valor recebido ainda." />
              ) : (
                receivable.payments.map((payment) => {
                  const account = accountById.get(payment.accountId);
                  return (
                    <View key={payment.id} style={styles.paymentCard}>
                      <View style={styles.paymentTop}>
                        <Text style={styles.paymentAmount}>{formatMoney(payment.amount)}</Text>
                        <Text style={styles.paymentDate}>{formatDate(payment.receivedAt)}</Text>
                      </View>
                      <Text style={styles.paymentMeta}>
                        {account ? `Conta ${account.name}` : 'Conta corrente'}
                      </Text>
                    </View>
                  );
                })
              )}

              {canReceive ? (
                <View style={styles.receiveCard}>
                  <Text style={styles.receiveTitle}>Registrar recebimento</Text>
                  <Text style={styles.receiveHint}>
                    Falta {formatMoney(receivable.remaining)} desta parcela.
                  </Text>
                  <View style={styles.receiveFields}>
                    <ChoiceGroup
                      label="Tipo de recebimento"
                      value={receiveMode}
                      onChange={(value) => setReceiveMode(value as 'full' | 'partial')}
                      options={[
                        { value: 'full', label: 'Integral' },
                        { value: 'partial', label: 'Parcial' },
                      ]}
                    />
                    {receiveMode === 'partial' ? (
                      <Field
                        label="Valor recebido"
                        value={partialAmount}
                        onChangeText={setPartialAmount}
                        keyboard="decimal-pad"
                        placeholder={formatMoney(receivable.remaining)}
                      />
                    ) : null}
                    {needsAccount ? (
                      <ChoiceGroup
                        label="Conta corrente"
                        value={selectedAccount}
                        onChange={setAccountId}
                        options={checkingAccounts.map((account) => ({
                          value: account.id,
                          label: account.name,
                        }))}
                      />
                    ) : (
                      <Notice message={`Recebimento na conta padrão de ${party?.name ?? 'terceiro'}.`} />
                    )}
                  </View>
                  <Button
                    label={
                      acting
                        ? 'Registrando...'
                        : receiveMode === 'full'
                          ? `Receber ${formatMoney(receivable.remaining)}`
                          : 'Registrar recebimento parcial'
                    }
                    disabled={acting}
                    onPress={() => void receive()}
                  />
                </View>
              ) : null}

              {canReactivate ? (
                <Button
                  label={acting ? 'Aguarde...' : 'Reativar recebimentos'}
                  variant="secondary"
                  disabled={acting}
                  onPress={() => void reactivate()}
                />
              ) : null}
            </>
          ) : (
            <Notice message="Esta despesa não possui controle de recebimento vinculado." />
          )}
        </>
      ) : null}
    </Screen>
  );
}

function SummaryRow({
  label,
  value,
  highlight,
  danger,
  emphasize,
}: {
  label: string;
  value: string;
  highlight?: boolean;
  danger?: boolean;
  emphasize?: boolean;
}) {
  return (
    <View style={styles.summaryRow}>
      <Text style={styles.summaryLabel}>{label}</Text>
      <Text
        style={[
          styles.summaryValue,
          emphasize ? styles.summaryEmphasize : null,
          highlight ? styles.summaryHighlight : null,
          danger ? styles.summaryDanger : null,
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
  title: { color: colors.ink, fontSize: 28, fontWeight: '800' },
  subtitle: { color: colors.muted, fontSize: 15 },
  purchaseCard: {
    backgroundColor: colors.surface,
    borderRadius: 16,
    borderWidth: 1,
    borderColor: colors.line,
    padding: 18,
    gap: 10,
  },
  partyKicker: {
    color: colors.primary,
    fontSize: 12,
    fontWeight: '800',
    letterSpacing: 0.5,
    textTransform: 'uppercase',
  },
  purchaseTitle: { color: colors.ink, fontSize: 20, fontWeight: '800', lineHeight: 26 },
  purchaseMeta: { color: colors.muted, fontSize: 14, lineHeight: 21 },
  purchaseAmountRow: {
    marginTop: 6,
    paddingTop: 14,
    borderTopWidth: 1,
    borderTopColor: colors.line,
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'baseline',
    gap: 16,
  },
  purchaseAmountLabel: { color: colors.muted, fontSize: 14, fontWeight: '700' },
  purchaseAmount: { color: colors.expense, fontSize: 20, fontWeight: '800' },
  summary: {
    backgroundColor: colors.surface,
    borderRadius: 16,
    borderWidth: 1,
    borderColor: colors.line,
    paddingHorizontal: 16,
    paddingVertical: 6,
  },
  summaryDivider: {
    height: 1,
    backgroundColor: colors.line,
  },
  summaryRow: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
    gap: 16,
    paddingVertical: 12,
  },
  summaryLabel: { flex: 1, color: colors.muted, fontSize: 14, fontWeight: '700' },
  summaryValue: { color: colors.ink, fontSize: 15, fontWeight: '800', textAlign: 'right' },
  summaryEmphasize: { fontSize: 18 },
  summaryHighlight: { color: colors.primary },
  summaryDanger: { color: colors.expense },
  section: {
    color: colors.muted,
    fontSize: 12,
    fontWeight: '800',
    letterSpacing: 0.7,
    textTransform: 'uppercase',
    marginTop: 8,
    marginBottom: 4,
  },
  paymentCard: {
    backgroundColor: colors.surface,
    borderRadius: 14,
    borderWidth: 1,
    borderColor: colors.line,
    padding: 16,
    gap: 8,
  },
  paymentTop: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'flex-start',
    gap: 16,
  },
  paymentAmount: { color: colors.income, fontSize: 17, fontWeight: '800' },
  paymentDate: { color: colors.ink, fontSize: 14, fontWeight: '700', lineHeight: 20 },
  paymentMeta: { color: colors.muted, fontSize: 13, lineHeight: 19 },
  receiveCard: {
    backgroundColor: colors.surface,
    borderRadius: 16,
    borderWidth: 1,
    borderColor: colors.line,
    padding: 18,
    gap: 14,
  },
  receiveTitle: {
    color: colors.ink,
    fontSize: 17,
    fontWeight: '800',
  },
  receiveHint: {
    color: colors.muted,
    fontSize: 14,
    lineHeight: 21,
    marginTop: -4,
  },
  receiveFields: {
    gap: 16,
  },
});