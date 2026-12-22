import { router } from 'expo-router';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import type { CreditCard, CreditCardStatement } from '../api/types';
import { resolveCardColor } from '../labels';
import { creditCardAccentColor } from '../creditCardVisual';
import { formatMoney } from '../format';
import { colors } from '../theme';
import { Notice } from './Notice';

export type CardMonthSummary = {
  card: CreditCard;
  statement: CreditCardStatement;
};

type Props = {
  summaries: CardMonthSummary[];
  month: number;
  year: number;
};

export function HomeMonthCards({ summaries, month, year }: Props) {
  const ordered = [...summaries].sort(
    (left, right) => right.statement.statementTotal - left.statement.statementTotal,
  );

  return (
    <>
      {ordered.length === 0 ? (
        <Notice message="Nenhum cartão cadastrado. Cadastre um cartão para acompanhar as faturas." />
      ) : (
        ordered.map(({ card, statement }) => (
          <Pressable
            key={card.id}
            accessibilityRole="button"
            onPress={() =>
              router.push({
                pathname: '/card-statement',
                params: { creditCardId: card.id, year: String(year), month: String(month) },
              })
            }
            style={styles.item}
          >
            <View
              style={[
                styles.stripe,
                { backgroundColor: creditCardAccentColor(card.name, resolveCardColor(card.color)) },
              ]}
            />
            <View style={styles.itemBody}>
              <Text style={styles.itemTitle}>{card.name}</Text>
              <Text style={styles.itemMeta}>
                Sua parte {formatMoney(statement.personalTotal)}
                {statement.thirdPartyTotal > 0
                  ? ` · de terceiros ${formatMoney(statement.thirdPartyTotal)}`
                  : ''}
              </Text>
            </View>
            <Text style={styles.itemAmount}>{formatMoney(statement.statementTotal)}</Text>
          </Pressable>
        ))
      )}
    </>
  );
}

const styles = StyleSheet.create({
  item: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 12,
    backgroundColor: colors.surface,
    borderRadius: 16,
    borderWidth: 1,
    borderColor: colors.line,
    padding: 14,
  },
  stripe: {
    width: 4,
    alignSelf: 'stretch',
    borderRadius: 4,
    minHeight: 40,
  },
  itemBody: {
    flex: 1,
    gap: 4,
  },
  itemTitle: {
    color: colors.ink,
    fontSize: 16,
    fontWeight: '700',
  },
  itemMeta: {
    color: colors.muted,
    fontSize: 13,
  },
  itemAmount: {
    color: colors.ink,
    fontSize: 15,
    fontWeight: '800',
  },
});