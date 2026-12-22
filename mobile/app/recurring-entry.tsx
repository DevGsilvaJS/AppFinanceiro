import { useCallback, useEffect, useState } from 'react';
import { Ionicons } from '@expo/vector-icons';
import { router, useLocalSearchParams } from 'expo-router';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { errorMessage } from '../src/api/client';
import {
  deleteRecurringEntry,
  getRecurringEntry,
  listAccounts,
  listCategories,
  updateRecurringEntry,
} from '../src/api/finance';
import { Button } from '../src/components/Button';
import { CategoryAutocomplete } from '../src/components/CategoryAutocomplete';
import { ChoiceGroup } from '../src/components/ChoiceGroup';
import { Field } from '../src/components/Field';
import { Notice } from '../src/components/Notice';
import { Screen } from '../src/components/Screen';
import { maskMoney, parseMoney } from '../src/format';
import { useRemote } from '../src/hooks/useRemote';
import { colors } from '../src/theme';

export default function RecurringEntryScreen() {
  const params = useLocalSearchParams<{ id?: string | string[] }>();
  const entryId = Array.isArray(params.id) ? params.id[0] : params.id;
  const load = useCallback(async () => {
    if (!entryId) return null;
    const [entry, accounts, categories] = await Promise.all([
      getRecurringEntry(entryId),
      listAccounts(),
      listCategories(),
    ]);
    return { entry, accounts, categories };
  }, [entryId]);
  const { data, error: loadError, loading } = useRemote(load);
  const [description, setDescription] = useState('');
  const [amount, setAmount] = useState('');
  const [categoryId, setCategoryId] = useState('');
  const [accountId, setAccountId] = useState('');
  const [postingDay, setPostingDay] = useState('');
  const [notes, setNotes] = useState('');
  const [ready, setReady] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);
  const [confirmingDelete, setConfirmingDelete] = useState(false);

  const entry = data?.entry;
  const expense = entry?.type === 'Expense';
  const accounts = (data?.accounts ?? []).filter((account) => account.isActive);
  const checkingAccounts = accounts.filter((account) => account.type === 'Checking');
  const categories = (data?.categories ?? []).filter(
    (category) => category.isActive && category.type === entry?.type,
  );
  const selectedAccount = accounts.some((account) => account.id === accountId)
    ? accountId
    : accounts[0]?.id || '';
  const selectedChecking = checkingAccounts.some((account) => account.id === accountId)
    ? accountId
    : checkingAccounts[0]?.id || '';
  const selectedCategory = categories.some((category) => category.id === categoryId) ? categoryId : '';

  useEffect(() => {
    if (!entry || ready) return;
    setDescription(entry.description);
    setAmount(maskMoney(String(Math.round(entry.amount * 100))));
    setCategoryId(entry.categoryId);
    setAccountId(entry.accountId ?? '');
    setPostingDay(String(entry.postingDay));
    setNotes(entry.notes ?? '');
    setReady(true);
  }, [entry, ready]);

  async function submit() {
    if (!entryId || !entry) return;
    const trimmed = description.trim();
    const parsedAmount = parseMoney(amount);
    const day = Number(postingDay);
    if (!trimmed) {
      setError('Descrição é obrigatória.');
      return;
    }
    if (parsedAmount === null || parsedAmount <= 0) {
      setError('Valor deve ser maior que zero e ter até 2 casas decimais.');
      return;
    }
    if (!selectedCategory) {
      setError('Selecione uma categoria na lista.');
      return;
    }
    if (expense && !selectedAccount) {
      setError('Despesa fixa exige uma conta.');
      return;
    }
    if (!expense && !selectedChecking) {
      setError('Receita fixa exige uma conta corrente.');
      return;
    }
    if (!Number.isInteger(day) || day < 1 || day > 31) {
      setError('O dia de lançamento deve estar entre 1 e 31.');
      return;
    }

    setSaving(true);
    setError(null);
    try {
      await updateRecurringEntry(entryId, {
        description: trimmed,
        amount: parsedAmount,
        categoryId: selectedCategory,
        postingDay: day,
        notes: notes.trim() ? notes.trim() : null,
        accountId: expense ? selectedAccount : selectedChecking,
      });
      router.back();
    } catch (caught) {
      setError(errorMessage(caught));
    } finally {
      setSaving(false);
    }
  }

  async function remove() {
    if (!entryId) return;
    setSaving(true);
    setError(null);
    try {
      await deleteRecurringEntry(entryId);
      router.back();
    } catch (caught) {
      setConfirmingDelete(false);
      setError(errorMessage(caught));
    } finally {
      setSaving(false);
    }
  }

  return (
    <Screen>
      <View style={styles.header}>
        <Pressable accessibilityRole="button" onPress={() => router.back()} hitSlop={8} style={styles.back}>
          <Ionicons name="chevron-back" size={18} color={colors.primary} />
          <Text style={styles.backText}>Fixos do mês</Text>
        </Pressable>
        <Text style={styles.title}>Editar fixo</Text>
        {expense ? (
          <Text style={styles.subtitle}>
            A alteração vale para os próximos meses. O que já foi lançado permanece.
          </Text>
        ) : null}
      </View>
      {loadError ? <Notice tone="error" message={loadError} /> : null}
      {error ? <Notice tone="error" message={error} /> : null}
      {loading && !data ? <Notice message="Carregando lançamento fixo..." /> : null}
      {!loading && !entry ? <Notice tone="error" message="Lançamento fixo não encontrado." /> : null}
      {entry ? (
        <>
          <Field label="Descrição" value={description} onChangeText={setDescription} placeholder="Aluguel" />
          <Field label="Valor" value={amount} onChangeText={setAmount} money />
          <Field
            label="Dia de lançamento"
            value={postingDay}
            onChangeText={(text) => setPostingDay(text.replace(/\D/g, '').slice(0, 2))}
            placeholder="5"
            keyboard="number-pad"
          />
          <CategoryAutocomplete
            label="Categoria"
            value={selectedCategory}
            onChange={setCategoryId}
            actionLabel="Cadastrar categoria"
            onAction={() =>
              router.push({ pathname: '/new-category', params: { type: entry.type } })
            }
            categories={categories.map((category) => ({
              id: category.id,
              name: category.name,
              color: category.color,
            }))}
          />
          <ChoiceGroup
            label={expense ? 'Conta' : 'Conta corrente'}
            value={expense ? selectedAccount : selectedChecking}
            onChange={setAccountId}
            options={(expense ? accounts : checkingAccounts).map((account) => ({
              value: account.id,
              label: account.name,
            }))}
          />
          <Field
            label="Observações"
            value={notes}
            onChangeText={setNotes}
            placeholder="Opcional"
            multiline
          />
          <Button
            label={saving ? 'Salvando...' : 'Salvar fixo'}
            onPress={() => void submit()}
            disabled={saving}
          />
          <Button
            label={confirmingDelete ? 'Confirmar exclusão' : 'Excluir fixo'}
            variant="danger"
            disabled={saving}
            onPress={() => {
              if (!confirmingDelete) {
                setConfirmingDelete(true);
                return;
              }
              void remove();
            }}
          />
        </>
      ) : null}
      <Button label="Cancelar" variant="secondary" onPress={() => router.back()} disabled={saving} />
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
});
