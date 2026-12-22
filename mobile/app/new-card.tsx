import { useState } from 'react';
import { router } from 'expo-router';
import { StyleSheet, Text, View } from 'react-native';
import { errorMessage } from '../src/api/client';
import { createCreditCard } from '../src/api/finance';
import { Button } from '../src/components/Button';
import { Field } from '../src/components/Field';
import { Notice } from '../src/components/Notice';
import { Screen } from '../src/components/Screen';
import { parseMoney } from '../src/format';
import { colors } from '../src/theme';

function parseDay(value: string) {
  if (!/^\d{1,2}$/.test(value.trim())) return null;
  const day = Number(value);
  return day >= 1 && day <= 28 ? day : null;
}

export default function NewCardScreen() {
  const [name, setName] = useState('');
  const [limit, setLimit] = useState('');
  const [closingDay, setClosingDay] = useState('');
  const [dueDay, setDueDay] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);

  async function submit() {
    const trimmed = name.trim();
    const parsedLimit = parseMoney(limit);
    const closing = parseDay(closingDay);
    const due = parseDay(dueDay);
    if (!trimmed) {
      setError('Nome é obrigatório.');
      return;
    }
    if (trimmed.length > 80) {
      setError('Nome deve ter no máximo 80 caracteres.');
      return;
    }
    if (parsedLimit === null || parsedLimit <= 0) {
      setError('Informe um limite maior que zero.');
      return;
    }
    if (closing === null) {
      setError('Dia de fechamento deve estar entre 1 e 28.');
      return;
    }
    if (due === null) {
      setError('Dia de vencimento deve estar entre 1 e 28.');
      return;
    }

    setSaving(true);
    setError(null);
    try {
      await createCreditCard({
        name: trimmed,
        limit: parsedLimit,
        closingDay: closing,
        dueDay: due,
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
      <Text style={styles.kicker}>Novo cartão</Text>
      <Text style={styles.title}>Cartão de crédito</Text>
      <Text style={styles.subtitle}>O limite e as datas da fatura ficam neste cartão.</Text>
      {error ? <Notice tone="error" message={error} /> : null}
      <Field label="Nome" value={name} onChangeText={setName} placeholder="Nubank" />
      <Field label="Limite" value={limit} onChangeText={setLimit} placeholder="0,00" money />
      <View style={styles.pair}>
        <View style={styles.pairItem}>
          <Field
            label="Fechamento"
            value={closingDay}
            onChangeText={setClosingDay}
            placeholder="3"
            keyboard="number-pad"
          />
        </View>
        <View style={styles.pairItem}>
          <Field
            label="Vencimento"
            value={dueDay}
            onChangeText={setDueDay}
            placeholder="10"
            keyboard="number-pad"
          />
        </View>
      </View>
      <Button label={saving ? 'Salvando...' : 'Cadastrar cartão'} onPress={() => void submit()} disabled={saving} />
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
  subtitle: {
    color: colors.muted,
    fontSize: 15,
    lineHeight: 21,
  },
  pair: {
    flexDirection: 'row',
    gap: 12,
  },
  pairItem: {
    flex: 1,
  },
});
