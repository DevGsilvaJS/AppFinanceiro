import { useCallback, useState } from 'react';
import { Ionicons } from '@expo/vector-icons';
import { router } from 'expo-router';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { errorMessage } from '../api/client';
import {
  listAccounts,
  listCategories,
  listRecurringEntries,
  listRecurringOccurrences,
  postRecurringOccurrence,
} from '../api/finance';
import { Button } from '../components/Button';
import { ChoiceGroup } from '../components/ChoiceGroup';
import { Notice } from '../components/Notice';
import { Screen } from '../components/Screen';
import { countLabel, formatDate, formatMoney } from '../format';
import { useRemote } from '../hooks/useRemote';
import { colors } from '../theme';

type Props = {
  showBack?: boolean;
};

export function RecurringListScreen({ showBack = false }: Props) {
  const load = useCallback(async () => {
    const [entries, occurrences, accounts, categories] = await Promise.all([
      listRecurringEntries(),
      listRecurringOccurrences(),
      listAccounts(),
      listCategories(),
    ]);
    return { entries, occurrences, accounts, categories };
  }, []);
  const { data, error, loading, refreshing, refresh } = useRemote(load);
  const [accountByOccurrence, setAccountByOccurrence] = useState<Record<string, string>>({});
  const [postingId, setPostingId] = useState<string | null>(null);
  const [actionError, setActionError] = useState<string | null>(null);
  const entries = data?.entries ?? [];
  const occurrences = data?.occurrences ?? [];
  const checkingAccounts = (data?.accounts ?? []).filter(
    (account) => account.isActive && account.type === 'Checking',
  );
  const pendingIncome = occurrences.filter(
    (occurrence) => occurrence.type === 'Income' && occurrence.status === 'Pending',
  );

  async function confirmIncome(occurrenceId: string) {
    const accountId = accountByOccurrence[occurrenceId] || checkingAccounts[0]?.id;
    if (!accountId) {
      setActionError('Cadastre uma conta corrente para lançar a receita fixa.');
      return;
    }

    setPostingId(occurrenceId);
    setActionError(null);
    try {
      await postRecurringOccurrence(occurrenceId, accountId);
      await refresh();
    } catch (caught) {
      setActionError(errorMessage(caught));
    } finally {
      setPostingId(null);
    }
  }

  return (
    <Screen refreshing={refreshing} onRefresh={() => void refresh()}>
      <View style={styles.header}>
        {showBack ? (
          <Pressable accessibilityRole="button" onPress={() => router.back()} hitSlop={8} style={styles.back}>
            <Ionicons name="chevron-back" size={18} color={colors.primary} />
            <Text style={styles.backText}>Início</Text>
          </Pressable>
        ) : null}
        <Text style={styles.title}>Fixos do mês</Text>
        <Text style={styles.subtitle}>
          {loading && !data
            ? 'Carregando lançamentos fixos...'
            : `${countLabel(entries.length, 'lançamento fixo', 'lançamentos fixos')} · acompanhe, edite ou exclua`}
        </Text>
      </View>
      {error ? <Notice tone="error" message={error} /> : null}
      {actionError ? <Notice tone="error" message={actionError} /> : null}
      <Notice message="Despesas fixas entram sozinhas no dia de lançamento. Receitas fixas pedem a conta corrente de cada mês." />
      <Button label="Nova movimentação" onPress={() => router.push('/new-transaction')} />

      <Text style={styles.sectionTitle}>Este mês</Text>
      {occurrences.length === 0 && !loading ? (
        <Notice message="Nenhum lançamento fixo neste mês. Marque a movimentação como despesa ou receita fixa." />
      ) : null}
      {occurrences.map((occurrence) => {
        const category = data?.categories.find((item) => item.id === occurrence.categoryId);
        const account = data?.accounts.find((item) => item.id === occurrence.accountId);
        const pending = occurrence.status === 'Pending';
        const selectedAccount =
          accountByOccurrence[occurrence.id] || checkingAccounts[0]?.id || '';
        return (
          <View key={occurrence.id} style={styles.card}>
            <View style={styles.cardTop}>
              <Text style={styles.name}>{occurrence.description}</Text>
              <Text style={[styles.amount, occurrence.type === 'Expense' ? styles.expense : styles.income]}>
                {formatMoney(occurrence.amount)}
              </Text>
            </View>
            <Text style={styles.meta}>
              {occurrence.type === 'Expense' ? 'Despesa fixa' : 'Receita fixa'} · dia {occurrence.postingDay} ·{' '}
              {formatDate(occurrence.dueDate)}
              {category ? ` · ${category.name}` : ''}
            </Text>
            <Text style={styles.meta}>
              {pending
                ? occurrence.type === 'Income'
                  ? 'Aguardando a conta corrente'
                  : 'Aguardando o dia de lançamento'
                : `Lançada${account ? ` em ${account.name}` : ''}`}
            </Text>
            {pending && occurrence.type === 'Income' ? (
              <>
                {checkingAccounts.length > 0 ? (
                  <ChoiceGroup
                    label="Conta corrente"
                    value={selectedAccount}
                    onChange={(value) =>
                      setAccountByOccurrence((current) => ({ ...current, [occurrence.id]: value }))
                    }
                    options={checkingAccounts.map((item) => ({ value: item.id, label: item.name }))}
                  />
                ) : (
                  <Notice message="Cadastre uma conta corrente para receber esta receita." />
                )}
                <Button
                  label={postingId === occurrence.id ? 'Lançando...' : 'Lançar receita'}
                  disabled={postingId !== null || checkingAccounts.length === 0}
                  onPress={() => void confirmIncome(occurrence.id)}
                />
              </>
            ) : null}
          </View>
        );
      })}

      {pendingIncome.length > 0 ? (
        <Text style={styles.hint}>
          {countLabel(pendingIncome.length, 'receita pendente', 'receitas pendentes')} neste mês.
        </Text>
      ) : null}

      <Text style={styles.sectionTitle}>Cadastro</Text>
      {entries.length === 0 && !loading ? (
        <Notice message="Nenhum fixo cadastrado ainda." />
      ) : null}
      {entries.map((entry) => {
        const account = data?.accounts.find((item) => item.id === entry.accountId);
        return (
          <Pressable
            key={entry.id}
            accessibilityRole="button"
            onPress={() => router.push({ pathname: '/recurring-entry', params: { id: entry.id } })}
            style={styles.card}
          >
            <View style={styles.cardTop}>
              <Text style={styles.name}>{entry.description}</Text>
              <Text style={[styles.amount, entry.type === 'Expense' ? styles.expense : styles.income]}>
                {formatMoney(entry.amount)}
              </Text>
            </View>
            <Text style={styles.meta}>
              {entry.type === 'Expense' ? 'Despesa fixa' : 'Receita fixa'} · todo dia {entry.postingDay}
              {account ? ` · ${account.name}` : ' · conta corrente a cada mês'}
            </Text>
            <Text style={styles.action}>Editar</Text>
          </Pressable>
        );
      })}
    </Screen>
  );
}

const styles = StyleSheet.create({
  header: {
    gap: 6,
  },
  back: {
    alignSelf: 'flex-start',
    flexDirection: 'row',
    alignItems: 'center',
    gap: 2,
    minHeight: 32,
  },
  backText: {
    color: colors.primary,
    fontSize: 15,
    fontWeight: '800',
  },
  title: {
    color: colors.ink,
    fontSize: 32,
    fontWeight: '800',
  },
  subtitle: {
    color: colors.muted,
    fontSize: 15,
    lineHeight: 21,
  },
  sectionTitle: {
    color: colors.ink,
    fontSize: 18,
    fontWeight: '800',
  },
  card: {
    backgroundColor: colors.surface,
    borderRadius: 18,
    borderWidth: 1,
    borderColor: colors.line,
    padding: 16,
    gap: 8,
  },
  cardTop: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
    gap: 12,
  },
  name: {
    flex: 1,
    color: colors.ink,
    fontSize: 18,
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
  meta: {
    color: colors.muted,
    fontSize: 14,
  },
  action: {
    color: colors.primary,
    fontSize: 14,
    fontWeight: '800',
  },
  hint: {
    color: colors.muted,
    fontSize: 13,
    lineHeight: 18,
  },
});