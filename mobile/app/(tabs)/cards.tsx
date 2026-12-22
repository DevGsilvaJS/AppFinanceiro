import { useCallback } from 'react';
import { router } from 'expo-router';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { listCreditCards, listTransactions } from '../../src/api/finance';
import { cardCommitted } from '../../src/balance';
import { Button } from '../../src/components/Button';
import { Notice } from '../../src/components/Notice';
import { Screen } from '../../src/components/Screen';
import { countLabel, formatMoney } from '../../src/format';
import { useRemote } from '../../src/hooks/useRemote';
import { colors } from '../../src/theme';

export default function CardsScreen() {
  const load = useCallback(async () => {
    const [cards, transactions] = await Promise.all([listCreditCards(), listTransactions()]);
    return { cards, transactions };
  }, []);
  const { data, error, loading, refreshing, refresh } = useRemote(load);
  const cards = data?.cards ?? [];

  return (
    <Screen refreshing={refreshing} onRefresh={() => void refresh()}>
      <View style={styles.header}>
        <Text style={styles.title}>Cartões</Text>
        <Text style={styles.subtitle}>
          {loading && !data ? 'Carregando cartões...' : countLabel(cards.length, 'cadastrado', 'cadastrados')}
        </Text>
      </View>
      {error ? <Notice tone="error" message={error} /> : null}
      <Button label="Cadastrar cartão" onPress={() => router.push('/new-card')} />
      <Button label="Terceiros" variant="secondary" onPress={() => router.push('/third-parties')} />
      {cards.length === 0 && !loading ? (
        <Notice message="Nenhum cartão ainda. Cadastre o limite, o fechamento e o vencimento." />
      ) : null}
      {cards.map((card) => {
        const committed = cardCommitted(card, data?.transactions ?? []);
        const available = card.limit - committed;
        return (
          <Pressable
            key={card.id}
            accessibilityRole="button"
            onPress={() => router.push({ pathname: '/card-statement', params: { creditCardId: card.id } })}
            style={styles.card}
          >
            <Text style={styles.name}>{card.name}</Text>
            <Text style={styles.meta}>
              Fecha dia {card.closingDay} · Vence dia {card.dueDay}
            </Text>
            <View style={styles.metrics}>
              <Metric label="Limite" value={formatMoney(card.limit)} />
              <Metric label="Comprometido" value={formatMoney(committed)} />
              <Metric label="Disponível" value={formatMoney(available)} />
            </View>
            <Text style={styles.action}>Ver demonstrativo</Text>
          </Pressable>
        );
      })}
    </Screen>
  );
}

function Metric({ label, value }: { label: string; value: string }) {
  return (
    <View style={styles.metric}>
      <Text style={styles.metricLabel}>{label}</Text>
      <Text style={styles.metricValue}>{value}</Text>
    </View>
  );
}

const styles = StyleSheet.create({
  header: {
    gap: 4,
  },
  title: {
    color: colors.ink,
    fontSize: 32,
    fontWeight: '800',
  },
  subtitle: {
    color: colors.muted,
    fontSize: 15,
  },
  card: {
    backgroundColor: colors.surface,
    borderRadius: 18,
    borderWidth: 1,
    borderColor: colors.line,
    padding: 16,
    gap: 8,
  },
  name: {
    color: colors.ink,
    fontSize: 18,
    fontWeight: '800',
  },
  meta: {
    color: colors.muted,
    fontSize: 14,
  },
  metrics: {
    flexDirection: 'row',
    gap: 8,
  },
  metric: {
    flex: 1,
    gap: 2,
  },
  metricLabel: {
    color: colors.muted,
    fontSize: 12,
    fontWeight: '700',
  },
  metricValue: {
    color: colors.ink,
    fontSize: 13,
    fontWeight: '800',
  },
  action: {
    color: colors.primary,
    fontSize: 14,
    fontWeight: '800',
  },
});
