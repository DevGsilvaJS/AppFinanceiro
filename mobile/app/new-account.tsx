import { useState } from 'react';
import { router, useLocalSearchParams } from 'expo-router';
import { StyleSheet, Text } from 'react-native';
import { createAccount } from '../src/api/finance';
import type { AccountType } from '../src/api/types';
import { errorMessage } from '../src/api/client';
import { Button } from '../src/components/Button';
import { ChoiceGroup } from '../src/components/ChoiceGroup';
import { Field } from '../src/components/Field';
import { Notice } from '../src/components/Notice';
import { Screen } from '../src/components/Screen';
import { parseMoney } from '../src/format';
import { accountTypes } from '../src/labels';
import { colors } from '../src/theme';

export default function NewAccountScreen() {
  const params = useLocalSearchParams<{ type?: string }>();
  const checkingOnly = params.type === 'Checking';
  const [name, setName] = useState('');
  const [type, setType] = useState<AccountType>(checkingOnly ? 'Checking' : 'Wallet');
  const [agency, setAgency] = useState('');
  const [accountNumber, setAccountNumber] = useState('');
  const [balance, setBalance] = useState('0,00');
  const [error, setError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);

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
      if (!trimmedAgency) {
        setError('Agência é obrigatória.');
        return;
      }
      if (trimmedAgency.length > 10) {
        setError('Agência deve ter no máximo 10 caracteres.');
        return;
      }
      if (!trimmedAccount) {
        setError('Conta é obrigatória.');
        return;
      }
      if (trimmedAccount.length > 20) {
        setError('Conta deve ter no máximo 20 caracteres.');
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
      await createAccount({
        name: trimmed,
        type,
        initialBalance,
        agency: type === 'Checking' ? trimmedAgency : null,
        accountNumber: type === 'Checking' ? trimmedAccount : null,
      });
      router.back();
    } catch (caught) {
      setError(errorMessage(caught));
    } finally {
      setSaving(false);
    }
  }

  return (
    <Screen>
      <Text style={styles.kicker}>{checkingOnly ? 'Contas correntes' : 'Nova conta'}</Text>
      <Text style={styles.title}>
        {checkingOnly ? 'Dados bancários da conta' : 'Onde o dinheiro fica'}
      </Text>
      {error ? <Notice tone="error" message={error} /> : null}
      <Field
        label="Nome"
        value={name}
        onChangeText={setName}
        placeholder={checkingOnly ? 'Conta principal' : 'Carteira'}
      />
      {checkingOnly ? null : (
        <ChoiceGroup label="Tipo" value={type} options={accountTypes} onChange={setType} />
      )}
      {type === 'Checking' ? (
        <>
          <Field
            label="Agência"
            value={agency}
            onChangeText={setAgency}
            placeholder="1234"
            keyboard="number-pad"
          />
          <Field
            label="Conta"
            value={accountNumber}
            onChangeText={setAccountNumber}
            placeholder="12345-6"
            keyboard="number-pad"
          />
        </>
      ) : null}
      <Field
        label="Saldo inicial"
        value={balance}
        onChangeText={setBalance}
        placeholder="0,00"
        money
        allowNegative
      />
      <Button
        label={saving ? 'Salvando...' : checkingOnly ? 'Cadastrar conta corrente' : 'Cadastrar conta'}
        onPress={() => void submit()}
        disabled={saving}
      />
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
});