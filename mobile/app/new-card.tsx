import { useCallback, useEffect, useState } from 'react';
import { router, useLocalSearchParams } from 'expo-router';
import { StyleSheet, Text, View } from 'react-native';
import { ApiError, errorMessage } from '../src/api/client';
import {
  createCreditCard,
  deleteCreditCard,
  listCreditCards,
  listTransactions,
  updateCreditCard,
} from '../src/api/finance';
import { Button } from '../src/components/Button';
import { ColorSelect } from '../src/components/ColorSelect';
import { Field } from '../src/components/Field';
import { Notice } from '../src/components/Notice';
import { Screen } from '../src/components/Screen';
import { useRemote } from '../src/hooks/useRemote';
import { formatMoney, parseMoney } from '../src/format';
import { cardColors, defaultCardColor, resolveCardColor } from '../src/labels';
import { colors } from '../src/theme';

function parseDay(value: string) {
  if (!/^\d{1,2}$/.test(value.trim())) return null;
  const day = Number(value);
  return day >= 1 && day <= 28 ? day : null;
}

export default function NewCardScreen() {
  const params = useLocalSearchParams<{ creditCardId?: string | string[] }>();
  const creditCardId = Array.isArray(params.creditCardId) ? params.creditCardId[0] : params.creditCardId;
  const editing = Boolean(creditCardId);

  const load = useCallback(async () => {
    if (!creditCardId) return null;
    const [cards, transactions] = await Promise.all([listCreditCards(), listTransactions()]);
    const card = cards.find((item) => item.id === creditCardId) ?? null;
    const hasUsage = card
      ? transactions.some((item) => item.creditCardId === card.id)
      : false;
    return { card, hasUsage };
  }, [creditCardId]);
  const { data, error: loadError, loading: loadingCard } = useRemote(load);

  const [name, setName] = useState('');
  const [cardColor, setCardColor] = useState(() => defaultCardColor());
  const [limit, setLimit] = useState('');
  const [closingDay, setClosingDay] = useState('');
  const [dueDay, setDueDay] = useState('');
  const [ready, setReady] = useState(!editing);
  const [error, setError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);
  const [confirmingDelete, setConfirmingDelete] = useState(false);

  useEffect(() => {
    if (!editing || ready) return;
    if (loadingCard || data == null) return;
    if (!data.card) {
      setError('Cartão não encontrado.');
      setReady(true);
      return;
    }
    const card = data.card;
    setName(card.name);
    setCardColor(resolveCardColor(card.color));
    setLimit(formatMoney(card.limit).replace(/\s/g, ''));
    setClosingDay(String(card.closingDay));
    setDueDay(String(card.dueDay));
    setReady(true);
  }, [data, editing, loadingCard, ready]);

  async function submit() {
    const trimmed = name.trim();
    const parsedLimit = parseMoney(limit);
    const closing = parseDay(closingDay);
    const due = parseDay(dueDay);
    if (!trimmed) {
      setError('Nome é obrigatório.');
      return;
    }
    if (parsedLimit === null || parsedLimit <= 0) {
      setError('Informe um limite maior que zero.');
      return;
    }
    if (closing === null || due === null) {
      setError('Fechamento e vencimento devem estar entre 1 e 28.');
      return;
    }

    setSaving(true);
    setError(null);
    try {
      const input = {
        name: trimmed,
        color: cardColor,
        limit: parsedLimit,
        closingDay: closing,
        dueDay: due,
      };
      const id = data?.card?.id ?? creditCardId;
      if (id) await updateCreditCard(id, input);
      else await createCreditCard(input);
      router.back();
    } catch (caught) {
      if (caught instanceof ApiError && caught.status === 404 && (data?.card?.id ?? creditCardId)) {
        setError(
          'A API respondeu 404 ao salvar. A instância em execução provavelmente está desatualizada: pare a API, rode o projeto MeuFinanceiro.API de novo (com migrations) e tente outra vez.',
        );
      } else {
        setError(errorMessage(caught));
      }
    } finally {
      setSaving(false);
    }
  }

  async function remove() {
    if (!creditCardId) return;
    if (!confirmingDelete) {
      setConfirmingDelete(true);
      return;
    }
    setSaving(true);
    setError(null);
    try {
      await deleteCreditCard(creditCardId);
      router.back();
    } catch (caught) {
      setError(errorMessage(caught));
      setConfirmingDelete(false);
    } finally {
      setSaving(false);
    }
  }

  return (
    <Screen>
      <Text style={styles.kicker}>{editing ? 'Editar cartão' : 'Novo cartão'}</Text>
      <Text style={styles.title}>Cartão de crédito</Text>
      {!editing ? (
        <Text style={styles.subtitle}>O limite e as datas da fatura ficam neste cartão.</Text>
      ) : null}
      {loadError ? <Notice tone="error" message={loadError} /> : null}
      {error ? <Notice tone="error" message={error} /> : null}
      {editing && (loadingCard || !ready) ? <Notice message="Carregando cartão..." /> : null}
      {!editing || (ready && !loadingCard) ? (
        <>
          <Field label="Nome" value={name} onChangeText={setName} placeholder="Nubank" />
          <ColorSelect
            label="Cor"
            value={cardColor}
            onChange={setCardColor}
            options={[...cardColors]}
          />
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
        </>
      ) : null}
      <Button
        label={saving ? 'Salvando...' : editing ? 'Salvar alterações' : 'Cadastrar cartão'}
        onPress={() => void submit()}
        disabled={saving || (editing && (loadingCard || !ready || !data?.card))}
      />
      {editing ? (
        <>
          <Button
            label={confirmingDelete ? 'Confirmar exclusão' : 'Excluir cartão'}
            variant="secondary"
            disabled={saving}
            onPress={() => void remove()}
          />
          {confirmingDelete ? (
            <Notice tone="error" message="Só é possível excluir cartões sem despesas vinculadas." />
          ) : null}
        </>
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