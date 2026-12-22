import { useCallback, useEffect, useState } from 'react';
import { Ionicons } from '@expo/vector-icons';
import { router, useLocalSearchParams } from 'expo-router';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { errorMessage } from '../src/api/client';
import {
  createAccount,
  deleteAccount,
  listAccounts,
  listTransactions,
  updateAccount,
} from '../src/api/finance';
import type { AccountType } from '../src/api/types';
import { Button } from '../src/components/Button';
import { ChoiceGroup } from '../src/components/ChoiceGroup';
import { Field } from '../src/components/Field';
import { Notice } from '../src/components/Notice';
import { Screen } from '../src/components/Screen';
import { formatMoney, parseMoney } from '../src/format';
import { useRemote } from '../src/hooks/useRemote';
import { accountTypes } from '../src/labels';
import { colors, space } from '../src/theme';

const statusOptions = [
  { value: 'active', label: 'Ativa' },
  { value: 'inactive', label: 'Inativa' },
];

export default function NewAccountScreen() {
  const params = useLocalSearchParams<{ type?: string; accountId?: string | string[] }>();
  const accountId = Array.isArray(params.accountId) ? params.accountId[0] : params.accountId;
  const checkingOnly = params.type === 'Checking';
  const editing = Boolean(accountId);

  const load = useCallback(async () => {
    if (!accountId) return null;
    const [accounts, transactions] = await Promise.all([listAccounts(), listTransactions()]);
    const account = accounts.find((item) => item.id === accountId) ?? null;
    const hasUsage = account ? transactions.some((item) => item.accountId === account.id) : false;
    return { account, hasUsage };
  }, [accountId]);
  const { data, error: loadError } = useRemote(load);

  const [name, setName] = useState('');
  const [type, setType] = useState<AccountType>(checkingOnly ? 'Checking' : 'Wallet');
  const [agency, setAgency] = useState('');
  const [accountNumber, setAccountNumber] = useState('');
  const [balance, setBalance] = useState('0,00');
  const [status, setStatus] = useState<'active' | 'inactive'>('active');
  const [ready, setReady] = useState(!editing);
  const [error, setError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);
  const [confirmingDelete, setConfirmingDelete] = useState(false);

  const hasUsage = data?.hasUsage ?? false;
  const canEditBalance = editing && !hasUsage;
  const isCheckingForm = type === 'Checking' || checkingOnly;

  useEffect(() => {
    if (!editing || !data?.account || ready) return;
    const account = data.account;
    setName(account.name);
    setType(account.type);
    setAgency(account.agency ?? '');
    setAccountNumber(account.accountNumber ?? '');
    setBalance(formatMoney(account.initialBalance).replace(/\s/g, ''));
    setStatus(account.isActive ? 'active' : 'inactive');
    setReady(true);
  }, [data, editing, ready]);

  async function submit() {
    const trimmed = name.trim();
    const trimmedAgency = agency.trim();
    const trimmedAccount = accountNumber.trim();
    const initialBalance = parseMoney(balance);
    if (!trimmed) {
      setError('Nome é obrigatório.');
      return;
    }
    if (trimmed.length > 120) {
      setError('Nome deve ter no máximo 120 caracteres.');
      return;
    }
    if (type === 'Checking') {
      if (!trimmedAgency || !trimmedAccount) {
        setError('Informe agência e conta.');
        return;
      }
    }
    if (initialBalance === null) {
      setError('Informe um saldo inicial com até 2 casas decimais.');
      return;
    }

    setSaving(true);
    setError(null);
    try {
      if (accountId) {
        await updateAccount(accountId, {
          name: trimmed,
          isActive: status === 'active',
          agency: type === 'Checking' ? trimmedAgency : null,
          accountNumber: type === 'Checking' ? trimmedAccount : null,
          initialBalance: canEditBalance ? initialBalance : null,
        });
      } else {
        await createAccount({
          name: trimmed,
          type,
          initialBalance,
          agency: type === 'Checking' ? trimmedAgency : null,
          accountNumber: type === 'Checking' ? trimmedAccount : null,
        });
      }
      router.back();
    } catch (caught) {
      setError(errorMessage(caught));
    } finally {
      setSaving(false);
    }
  }

  if (editing && !ready && !loadError) {
    return (
      <Screen>
        <Notice message="Carregando conta..." />
      </Screen>
    );
  }

  async function remove() {
    if (!accountId) return;
    if (!confirmingDelete) {
      setConfirmingDelete(true);
      return;
    }
    setSaving(true);
    setError(null);
    try {
      await deleteAccount(accountId);
      router.back();
    } catch (caught) {
      setError(errorMessage(caught));
      setConfirmingDelete(false);
    } finally {
      setSaving(false);
    }
  }

  if (isCheckingForm) {
    return (
      <Screen>
        <View style={styles.checkingHeader}>
          <Pressable accessibilityRole="button" onPress={() => router.back()} hitSlop={8} style={styles.back}>
            <Ionicons name="chevron-back" size={18} color={colors.primary} />
            <Text style={styles.backText}>Voltar</Text>
          </Pressable>
          <Text style={styles.checkingKicker}>
            {editing ? 'Conta corrente' : 'Nova conta corrente'}
          </Text>
          <Text style={styles.checkingTitle}>
            {editing ? 'Editar dados bancários' : 'Cadastro bancário'}
          </Text>
        </View>

        {loadError ? <Notice tone="error" message={loadError} /> : null}
        {error ? <Notice tone="error" message={error} /> : null}

        <View style={styles.panel}>
          <Field
            label="Nome"
            value={name}
            onChangeText={setName}
            placeholder="Conta principal"
          />
        </View>

        <View style={styles.panel}>
          <View style={styles.pair}>
            <View style={styles.pairItem}>
              <Field label="Agência" value={agency} onChangeText={setAgency} placeholder="1234" keyboard="number-pad" />
            </View>
            <View style={styles.pairItem}>
              <Field
                label="Conta"
                value={accountNumber}
                onChangeText={setAccountNumber}
                placeholder="12345-6"
                keyboard="number-pad"
              />
            </View>
          </View>
        </View>

        <View style={styles.panel}>
          <Field
            label="Saldo inicial"
            value={balance}
            onChangeText={setBalance}
            placeholder="0,00"
            money
            allowNegative
            editable={!editing || canEditBalance}
          />
          {editing && hasUsage ? (
            <Notice message="Com movimentações na conta, o saldo inicial não pode ser alterado." />
          ) : null}
        </View>

        {editing ? (
          <View style={styles.panel}>
            <ChoiceGroup
              label="Situação"
              value={status}
              onChange={(value) => setStatus(value as 'active' | 'inactive')}
              options={statusOptions}
            />
          </View>
        ) : null}

        <Button
          label={
            saving
              ? 'Salvando...'
              : editing
                ? 'Salvar alterações'
                : 'Cadastrar conta corrente'
          }
          onPress={() => void submit()}
          disabled={saving || (editing && !ready)}
        />
        {editing ? (
          <>
            <Button
              label={confirmingDelete ? 'Confirmar exclusão' : 'Excluir conta'}
              variant="secondary"
              disabled={saving}
              onPress={() => void remove()}
            />
            {confirmingDelete ? (
              <Notice
                tone="error"
                message="Exclusão permitida apenas sem movimentações, fixos ou terceiros vinculados."
              />
            ) : null}
          </>
        ) : null}
      </Screen>
    );
  }

  return (
    <Screen>
      <Text style={styles.kicker}>{editing ? 'Editar conta' : 'Nova conta'}</Text>
      <Text style={styles.title}>{editing ? 'Dados da conta' : 'Onde o dinheiro fica'}</Text>
      {loadError ? <Notice tone="error" message={loadError} /> : null}
      {error ? <Notice tone="error" message={error} /> : null}
      <Field label="Nome" value={name} onChangeText={setName} placeholder="Carteira" />
      {editing ? null : <ChoiceGroup label="Tipo" value={type} options={accountTypes} onChange={setType} />}
      <Field
        label="Saldo inicial"
        value={balance}
        onChangeText={setBalance}
        placeholder="0,00"
        money
        allowNegative
        editable={!editing || canEditBalance}
      />
      {editing ? (
        <ChoiceGroup
          label="Situação"
          value={status}
          onChange={(value) => setStatus(value as 'active' | 'inactive')}
          options={statusOptions}
        />
      ) : null}
      <Button
        label={saving ? 'Salvando...' : editing ? 'Salvar' : 'Cadastrar conta'}
        onPress={() => void submit()}
        disabled={saving || (editing && !ready)}
      />
      {editing ? (
        <Button
          label={confirmingDelete ? 'Confirmar exclusão' : 'Excluir conta'}
          variant="secondary"
          disabled={saving}
          onPress={() => void remove()}
        />
      ) : null}
      <Button label="Cancelar" variant="secondary" onPress={() => router.back()} />
    </Screen>
  );
}

const styles = StyleSheet.create({
  kicker: {
    color: colors.primary,
    fontSize: 13,
    fontWeight: '800',
    textTransform: 'uppercase',
  },
  title: {
    color: colors.ink,
    fontSize: 32,
    fontWeight: '800',
  },
  checkingHeader: {
    gap: 8,
    marginBottom: 4,
  },
  back: {
    alignSelf: 'flex-start',
    flexDirection: 'row',
    alignItems: 'center',
    gap: 2,
    minHeight: 32,
    marginBottom: 4,
  },
  backText: {
    color: colors.primary,
    fontSize: 15,
    fontWeight: '800',
  },
  checkingKicker: {
    color: colors.primary,
    fontSize: 13,
    fontWeight: '800',
    letterSpacing: 0.4,
    textTransform: 'uppercase',
  },
  checkingTitle: {
    color: colors.ink,
    fontSize: 30,
    fontWeight: '800',
    lineHeight: 36,
  },
  panel: {
    backgroundColor: colors.surface,
    borderRadius: space.radius,
    borderWidth: 1,
    borderColor: colors.line,
    padding: 16,
    gap: 12,
  },
  pair: {
    flexDirection: 'row',
    gap: 12,
  },
  pairItem: {
    flex: 1,
  },
});