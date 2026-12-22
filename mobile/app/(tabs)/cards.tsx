import { useCallback } from 'react';
import { router } from 'expo-router';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { getCreditCardStatement, listCreditCards, listTransactions } from '../../src/api/finance';
import { cardCommitted } from '../../src/balance';
import { Button } from '../../src/components/Button';
import { EditIconButton } from '../../src/components/EditIconButton';
import { Notice } from '../../src/components/Notice';
import { Screen } from '../../src/components/Screen';
import { creditCardAccentColor } from '../../src/creditCardVisual';
import { countLabel, formatMoney } from '../../src/format';
import { useRemote } from '../../src/hooks/useRemote';
import { resolveCardColor } from '../../src/labels';
import { colors } from '../../src/theme';

const statementPeriod = new Date();

export default function CardsScreen() {
  const statementYear = statementPeriod.getFullYear();
  const statementMonth = statementPeriod.getMonth() + 1;

  const load = useCallback(async () => {
    const [cards, transactions] = await Promise.all([listCreditCards(), listTransactions()]);
    const summaries = await Promise.all(
      cards.map(async (card) => ({
        cardId: card.id,
        total: (await getCreditCardStatement(card.id, statementYear, statementMonth)).statementTotal,
      })),
    );
    const billByCard = new Map(summaries.map((item) => [item.cardId, item.total]));
    return { cards, transactions, billByCard };
  }, [statementMonth, statementYear]);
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
        const accent = creditCardAccentColor(card.name, resolveCardColor(card.color));
        const billTotal = data?.billByCard?.get(card.id) ?? 0;

        return (
          <View key={card.id} style={styles.card}>
            <View style={styles.cardHead}>
              <View style={[styles.stripe, { backgroundColor: accent }]} />
              <Text style={styles.name} numberOfLines={1}>
                {card.name}
              </Text>
              <Text style={styles.billTotal}>{formatMoney(billTotal)}</Text>
              <EditIconButton
                accessibilityLabel={`Editar ${card.name}`}
                onPress={() =>
                  router.push({ pathname: '/new-card', params: { creditCardId: card.id } })
                }
              />
            </View>

            <Pressable
              accessibilityRole="button"
              accessibilityLabel={`Demonstrativo de ${card.name}`}
              onPress={() =>
                router.push({ pathname: '/card-statement', params: { creditCardId: card.id } })
              }
              style={({ pressed }) => [styles.metrics, pressed ? styles.metricsPressed : null]}
            >
              <View style={styles.metric}>
                <Text style={styles.metricLabel}>Limite disponível</Text>
                <Text style={styles.metricValue}>{formatMoney(available)}</Text>
              </View>
              <View style={styles.metric}>
                <Text style={styles.metricLabel}>Comprometido</Text>
                <Text style={styles.metricValue}>{formatMoney(committed)}</Text>
              </View>
              <View style={styles.metric}>
                <Text style={styles.metricLabel}>Vencimento</Text>
                <Text style={styles.metricValue}>Dia {card.dueDay}</Text>
              </View>
            </Pressable>
          </View>
        );
      })}
    </Screen>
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
    borderRadius: 16,
    borderWidth: 1,
    borderColor: colors.line,
    padding: 14,
    gap: 12,
  },
  cardHead: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 10,
  },
  stripe: {
    width: 4,
    height: 22,
    borderRadius: 4,
  },
  name: {
    flex: 1,
    color: colors.ink,
    fontSize: 17,
    fontWeight: '800',
    minWidth: 0,
  },
  billTotal: {
    color: colors.ink,
    fontSize: 15,
    fontWeight: '800',
    flexShrink: 0,
  },
  metrics: {
    flexDirection: 'row',
    gap: 8,
    borderRadius: 12,
    paddingVertical: 4,
  },
  metricsPressed: {
    opacity: 0.88,
  },
  metric: {
    flex: 1,
    gap: 4,
    minWidth: 0,
  },
  metricLabel: {
    color: colors.muted,
    fontSize: 11,
    fontWeight: '700',
    lineHeight: 14,
  },
  metricValue: {
    color: colors.ink,
    fontSize: 14,
    fontWeight: '800',
  },
});