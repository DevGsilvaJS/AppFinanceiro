import { router } from 'expo-router';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import type { Account, Category, CreditCard, ThirdParty, Transaction } from '../api/types';
import { recentTransactions, signedAmount } from '../balance';
import { formatMoney } from '../format';
import { colors } from '../theme';
import { MovementSummaryLines } from './MovementSummaryLines';
import { Notice } from './Notice';

type Props = {
  transactions: Transaction[];
  categories: Category[];
  accounts: Account[];
  cards: CreditCard[];
  parties: ThirdParty[];
  limit?: number;
};

export function HomeRecentMovements({
  transactions,
  categories,
  accounts,
  cards,
  parties,
  limit = 8,
}: Props) {
  const items = recentTransactions(transactions, limit);

  return (
    <>
      {items.length === 0 ? (
        <Notice message="Nenhuma movimentação ainda. Lance uma receita ou despesa para começar." />
      ) : (
        items.map((transaction) => {
          const category = categories.find((item) => item.id === transaction.categoryId);
          const expense = transaction.type === 'Expense';
          const cancelled = transaction.status === 'Cancelled';
          return (
            <View key={transaction.id} style={styles.item}>
              <View style={styles.itemTop}>
                <Text style={[styles.itemTitle, cancelled ? styles.cancelled : null]} numberOfLines={1}>
                  {transaction.description}
                </Text>
                <Text
                  style={[
                    styles.itemAmount,
                    expense ? styles.expense : styles.income,
                    cancelled ? styles.cancelled : null,
                  ]}
                >
                  {expense ? '−' : '+'}
                  {formatMoney(Math.abs(signedAmount(transaction)))}
                </Text>
              </View>
              <MovementSummaryLines
                transaction={transaction}
                category={category}
                accounts={accounts}
                cards={cards}
                parties={parties}
                compactDate
              />
            </View>
          );
        })
      )}

      <Pressable
        accessibilityRole="button"
        onPress={() => router.push('/(tabs)/transactions')}
        style={({ pressed }) => [styles.link, pressed ? styles.linkPressed : null]}
      >
        <Text style={styles.linkText}>Ver todos os movimentos</Text>
      </Pressable>
    </>
  );
}

const styles = StyleSheet.create({
  item: {
    backgroundColor: colors.surface,
    borderRadius: 16,
    borderWidth: 1,
    borderColor: colors.line,
    padding: 14,
    gap: 6,
  },
  itemTop: {
    flexDirection: 'row',
    alignItems: 'flex-start',
    gap: 12,
  },
  itemTitle: {
    flex: 1,
    color: colors.ink,
    fontSize: 16,
    fontWeight: '700',
    minWidth: 0,
  },
  itemAmount: {
    fontSize: 15,
    fontWeight: '800',
    flexShrink: 0,
  },
  income: {
    color: colors.income,
  },
  expense: {
    color: colors.expense,
  },
  cancelled: {
    opacity: 0.45,
  },
  link: {
    alignSelf: 'flex-start',
    paddingVertical: 4,
  },
  linkPressed: {
    opacity: 0.75,
  },
  linkText: {
    color: colors.primary,
    fontSize: 14,
    fontWeight: '800',
  },
});