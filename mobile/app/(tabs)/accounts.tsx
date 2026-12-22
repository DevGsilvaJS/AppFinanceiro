import { useCallback } from 'react';
import { router } from 'expo-router';
import { StyleSheet, Text, View } from 'react-native';
import { listAccounts, listTransactions } from '../../src/api/finance';
import { accountBalance } from '../../src/balance';
import { Button } from '../../src/components/Button';
import { EditIconButton } from '../../src/components/EditIconButton';
import { ViewDetailIconButton } from '../../src/components/ViewDetailIconButton';
import { Notice } from '../../src/components/Notice';
import { Screen } from '../../src/components/Screen';
import { countLabel, formatMoney } from '../../src/format';
import { useRemote } from '../../src/hooks/useRemote';
import { accountTypes, labelOf } from '../../src/labels';
import { colors } from '../../src/theme';

export default function AccountsScreen() {
  const load = useCallback(async () => {
    const [accounts, transactions] = await Promise.all([listAccounts(), listTransactions()]);
    return { accounts, transactions };
  }, []);
  const { data, error, loading, refreshing, refresh } = useRemote(load);
  const accounts = data?.accounts ?? [];

  return (
    <Screen refreshing={refreshing} onRefresh={() => void refresh()}>
      <View style={styles.header}>
        <Text style={styles.title}>Contas</Text>
        <Text style={styles.subtitle}>
          {loading && !data ? 'Carregando contas...' : countLabel(accounts.length, 'cadastrada', 'cadastradas')}
        </Text>
      </View>
      {error ? <Notice tone="error" message={error} /> : null}
      <Button label="Nova conta" onPress={() => router.push('/new-account')} />
      {accounts.length === 0 && !loading ? (
        <Notice message="Nenhuma conta ainda. A carteira, a conta corrente e a poupança aparecem aqui." />
      ) : null}
      {accounts.map((account) => {
        const content = (
          <>
            <View style={styles.cardHeader}>
              <Text style={styles.name}>{account.name}</Text>
              {account.type === 'Checking' ? (
                <ViewDetailIconButton
                  accessibilityLabel={`Ver detalhamento de ${account.name}`}
                  onPress={() =>
                    router.push({ pathname: '/account-detail', params: { accountId: account.id } })
                  }
                />
              ) : null}
              <EditIconButton
                accessibilityLabel={`Editar ${account.name}`}
                onPress={() =>
                  router.push({ pathname: '/new-account', params: { accountId: account.id } })
                }
              />
            </View>
            <Text style={styles.type}>{labelOf(accountTypes, account.type)}</Text>
            <Text style={styles.balance}>
              {formatMoney(accountBalance(account, data?.transactions ?? []))}
            </Text>
            {account.type === 'Checking' ? (
              <Text style={styles.meta}>
                Ag. {account.agency?.trim() || '—'} · Cc {account.accountNumber?.trim() || '—'}
              </Text>
            ) : null}
            {!account.isActive ? <Text style={styles.inactive}>Inativa</Text> : null}
          </>
        );

        return (
          <View key={account.id} style={styles.card}>
            {content}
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
    borderRadius: 18,
    borderWidth: 1,
    borderColor: colors.line,
    padding: 16,
    gap: 6,
  },
  cardHeader: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 8,
  },
  name: {
    flex: 1,
    color: colors.ink,
    fontSize: 18,
    fontWeight: '800',
  },
  type: {
    color: colors.primary,
    fontWeight: '700',
  },
  balance: {
    color: colors.ink,
    fontSize: 28,
    fontWeight: '800',
  },
  meta: {
    color: colors.muted,
    fontSize: 14,
  },
  inactive: {
    color: colors.warning,
    fontWeight: '700',
  },
});
