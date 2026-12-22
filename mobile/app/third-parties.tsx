import { useCallback } from 'react';
import { Ionicons } from '@expo/vector-icons';
import { router } from 'expo-router';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { listThirdParties, listTransactions } from '../src/api/finance';
import { thirdPartyOwed, thirdPartyPurchaseCount } from '../src/balance';
import { Button } from '../src/components/Button';
import { Notice } from '../src/components/Notice';
import { Screen } from '../src/components/Screen';
import { countLabel, formatMoney } from '../src/format';
import { useRemote } from '../src/hooks/useRemote';
import { colors } from '../src/theme';

export default function ThirdPartiesScreen() {
  const load = useCallback(async () => {
    const [parties, transactions] = await Promise.all([listThirdParties(), listTransactions()]);
    return { parties, transactions };
  }, []);
  const { data, error, loading, refreshing, refresh } = useRemote(load);
  const parties = data?.parties ?? [];
  const owed = parties.reduce(
    (total, party) => total + thirdPartyOwed(party.id, data?.transactions ?? []),
    0,
  );

  return (
    <Screen refreshing={refreshing} onRefresh={() => void refresh()}>
      <View style={styles.header}>
        <Pressable accessibilityRole="button" onPress={() => router.back()} hitSlop={8} style={styles.back}>
          <Ionicons name="chevron-back" size={18} color={colors.primary} />
          <Text style={styles.backText}>Voltar</Text>
        </Pressable>
        <Text style={styles.title}>Terceiros</Text>
        <Text style={styles.subtitle}>
          {loading && !data
            ? 'Carregando pessoas...'
            : `${countLabel(parties.length, 'pessoa', 'pessoas')} · ${formatMoney(owed)} a cobrar`}
        </Text>
      </View>
      {error ? <Notice tone="error" message={error} /> : null}
      <Button label="Cadastrar terceiro" onPress={() => router.push('/third-party')} />
      {parties.length === 0 && !loading ? (
        <Notice message="Nenhuma pessoa ainda. Marque a despesa do cartão como de outra pessoa ou cadastre o nome aqui." />
      ) : null}
      {parties.map((party) => {
        const amount = thirdPartyOwed(party.id, data?.transactions ?? []);
        const purchases = thirdPartyPurchaseCount(party.id, data?.transactions ?? []);
        return (
          <Pressable
            key={party.id}
            accessibilityRole="button"
            onPress={() => router.push({ pathname: '/third-party', params: { id: party.id } })}
            style={styles.card}
          >
            <View style={styles.cardTop}>
              <Text style={styles.name}>{party.name}</Text>
              <Text style={styles.amount}>{formatMoney(amount)}</Text>
            </View>
            <Text style={styles.meta}>
              {purchases === 1 ? '1 compra' : `${purchases} compras`} · a cobrar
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
  card: {
    backgroundColor: colors.surface,
    borderRadius: 18,
    borderWidth: 1,
    borderColor: colors.line,
    padding: 16,
    gap: 6,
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
    color: colors.expense,
    fontSize: 16,
    fontWeight: '800',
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
});
