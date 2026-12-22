import { useCallback, useEffect, useState } from 'react';
import { Ionicons } from '@expo/vector-icons';
import { router, useLocalSearchParams } from 'expo-router';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { errorMessage } from '../src/api/client';
import {
  createThirdParty,
  deleteThirdParty,
  listAccounts,
  listCreditCards,
  listTransactions,
  listThirdParties,
  updateThirdParty,
} from '../src/api/finance';
import { ChoiceGroup } from '../src/components/ChoiceGroup';
import { movementOrigin, thirdPartyOwed } from '../src/balance';
import { AuthorName } from '../src/components/AuthorName';
import { Button } from '../src/components/Button';
import { Field } from '../src/components/Field';
import { Notice } from '../src/components/Notice';
import { Screen } from '../src/components/Screen';
import { formatDate, formatMoney } from '../src/format';
import { useRemote } from '../src/hooks/useRemote';
import { colors } from '../src/theme';

export default function ThirdPartyScreen() {
  const params = useLocalSearchParams<{ id?: string | string[] }>();
  const partyId = Array.isArray(params.id) ? params.id[0] : params.id;
  const editing = Boolean(partyId);
  const load = useCallback(async () => {
    const [parties, transactions, cards, accounts] = await Promise.all([
      listThirdParties(),
      listTransactions(),
      listCreditCards(),
      listAccounts(),
    ]);
    return { parties, transactions, cards, accounts };
  }, []);
  const { data, error: loadError, loading } = useRemote(load);
  const party = data?.parties.find((item) => item.id === partyId) ?? null;
  const expenses = (data?.transactions ?? []).filter(
    (transaction) => transaction.thirdPartyId === partyId && transaction.status !== 'Cancelled',
  );
  const [name, setName] = useState('');
  const [defaultAccountId, setDefaultAccountId] = useState('');
  const [ready, setReady] = useState(!editing);
  const checkingAccounts = (data?.accounts ?? []).filter(
    (account) => account.isActive && account.type === 'Checking',
  );
  const [error, setError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);
  const [confirmingDelete, setConfirmingDelete] = useState(false);

  useEffect(() => {
    if (!editing || !party || ready) return;
    setName(party.name);
    setDefaultAccountId(party.defaultReceivingAccountId ?? '');
    setReady(true);
  }, [editing, party, ready]);

  async function submit() {
    const trimmed = name.trim();
    if (!trimmed) {
      setError('Nome é obrigatório.');
      return;
    }
    if (trimmed.length > 80) {
      setError('Nome deve ter no máximo 80 caracteres.');
      return;
    }

    setSaving(true);
    setError(null);
    try {
      const payload = {
        name: trimmed,
        defaultReceivingAccountId: defaultAccountId || null,
      };
      if (partyId) await updateThirdParty(partyId, payload);
      else await createThirdParty(payload);
      router.back();
    } catch (caught) {
      setError(errorMessage(caught));
    } finally {
      setSaving(false);
    }
  }

  async function remove() {
    if (!partyId) return;
    setSaving(true);
    setError(null);
    try {
      await deleteThirdParty(partyId);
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
          <Text style={styles.backText}>Terceiros</Text>
        </Pressable>
        <Text style={styles.title}>{editing ? 'Editar terceiro' : 'Novo terceiro'}</Text>
        <Text style={styles.subtitle}>
          {editing && party
            ? `${formatMoney(thirdPartyOwed(party.id, data?.transactions ?? []))} em despesas no seu cartão.`
            : 'O nome fica disponível ao lançar uma despesa no cartão.'}
        </Text>
      </View>
      {loadError ? <Notice tone="error" message={loadError} /> : null}
      {error ? <Notice tone="error" message={error} /> : null}
      {editing && loading && !party ? <Notice message="Carregando pessoa..." /> : null}
      {editing && !loading && data && !party ? (
        <Notice tone="error" message="Terceiro não encontrado." />
      ) : null}
      <Field
        label="Nome"
        value={name}
        onChangeText={(text) => {
          setName(text);
          setConfirmingDelete(false);
        }}
        placeholder="Mãe"
      />
      {checkingAccounts.length > 0 ? (
        <ChoiceGroup
          label="Conta padrão para recebimentos"
          value={defaultAccountId || 'none'}
          onChange={(value) => setDefaultAccountId(value === 'none' ? '' : value)}
          options={[
            { value: 'none', label: 'Sem conta padrão' },
            ...checkingAccounts.map((account) => ({ value: account.id, label: account.name })),
          ]}
        />
      ) : (
        <Notice message="Cadastre uma conta corrente para definir recebimentos automáticos deste terceiro." />
      )}
      <Button
        label={saving ? 'Salvando...' : editing ? 'Salvar nome' : 'Cadastrar terceiro'}
        onPress={() => void submit()}
        disabled={saving || (editing && !party)}
      />
      {editing && party ? (
        <>
          <Text style={styles.section}>Despesas</Text>
          {expenses.length === 0 ? (
            <Notice message="Nenhuma despesa vinculada. Dá para excluir esta pessoa." />
          ) : (
            expenses.map((transaction) => (
              <View key={transaction.id} style={styles.expense}>
                <View style={styles.expenseTop}>
                  <Text style={styles.expenseTitle}>{transaction.description}</Text>
                  <Text style={styles.expenseAmount}>{formatMoney(transaction.amount)}</Text>
                </View>
                <Text style={styles.expenseMeta}>
                  {formatDate(transaction.date)} ·{' '}
                  {movementOrigin(transaction, [], data?.cards ?? [], [party])}
                </Text>
                <AuthorName name={transaction.createdByName} />
              </View>
            ))
          )}
          <Button
            label={confirmingDelete ? 'Confirmar exclusão' : 'Excluir'}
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
  section: {
    color: colors.muted,
    fontSize: 12,
    fontWeight: '800',
    letterSpacing: 0.7,
    textTransform: 'uppercase',
  },
  expense: {
    backgroundColor: colors.surface,
    borderRadius: 16,
    borderWidth: 1,
    borderColor: colors.line,
    padding: 14,
    gap: 4,
  },
  expenseTop: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    gap: 12,
  },
  expenseTitle: {
    flex: 1,
    color: colors.ink,
    fontSize: 16,
    fontWeight: '800',
  },
  expenseAmount: {
    color: colors.expense,
    fontSize: 15,
    fontWeight: '800',
  },
  expenseMeta: {
    color: colors.muted,
    fontSize: 13,
    lineHeight: 18,
  },
});
