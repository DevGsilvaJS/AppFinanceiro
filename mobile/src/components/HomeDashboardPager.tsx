import { useCallback, useRef, useState } from 'react';
import {
  NativeScrollEvent,
  NativeSyntheticEvent,
  Pressable,
  ScrollView,
  StyleSheet,
  Text,
  useWindowDimensions,
  View,
} from 'react-native';
import type { CardMonthSummary } from './HomeMonthCards';
import { HomeMonthCards } from './HomeMonthCards';
import type { Account, Category, CreditCard, ThirdParty, Transaction } from '../api/types';
import { HomeRecentMovements } from './HomeRecentMovements';
import { colors, space } from '../theme';

type Page = 'cards' | 'movements';

type Props = {
  summaries: CardMonthSummary[];
  transactions: Transaction[];
  categories: Category[];
  accounts: Account[];
  cards: CreditCard[];
  parties: ThirdParty[];
  year: number;
  month: number;
};

export function HomeDashboardPager({
  summaries,
  transactions,
  categories,
  accounts,
  cards,
  parties,
  year,
  month,
}: Props) {
  const { width: windowWidth } = useWindowDimensions();
  const pageWidth = Math.min(windowWidth, 760) - space.screen * 2;
  const scrollRef = useRef<ScrollView>(null);
  const [page, setPage] = useState<Page>('cards');

  const goTo = useCallback(
    (target: Page) => {
      setPage(target);
      scrollRef.current?.scrollTo({ x: target === 'cards' ? 0 : pageWidth, animated: true });
    },
    [pageWidth],
  );

  function onScrollEnd(event: NativeSyntheticEvent<NativeScrollEvent>) {
    const index = Math.round(event.nativeEvent.contentOffset.x / Math.max(pageWidth, 1));
    setPage(index === 0 ? 'cards' : 'movements');
  }

  return (
    <View style={styles.wrap}>
      <View style={styles.tabs}>
        <Pressable
          accessibilityRole="button"
          accessibilityState={{ selected: page === 'cards' }}
          onPress={() => goTo('cards')}
          style={[styles.tab, page === 'cards' ? styles.tabActive : null]}
        >
          <Text style={[styles.tabLabel, page === 'cards' ? styles.tabLabelActive : null]}>
            Cartões no mês
          </Text>
        </Pressable>
        <Pressable
          accessibilityRole="button"
          accessibilityState={{ selected: page === 'movements' }}
          onPress={() => goTo('movements')}
          style={[styles.tab, page === 'movements' ? styles.tabActive : null]}
        >
          <Text style={[styles.tabLabel, page === 'movements' ? styles.tabLabelActive : null]}>
            Movimentações
          </Text>
        </Pressable>
      </View>

      <ScrollView
        ref={scrollRef}
        horizontal
        pagingEnabled
        nestedScrollEnabled
        showsHorizontalScrollIndicator={false}
        onMomentumScrollEnd={onScrollEnd}
        style={styles.pager}
        contentContainerStyle={styles.pagerContent}
      >
        <View style={[styles.page, { width: pageWidth }]}>
          <HomeMonthCards summaries={summaries} year={year} month={month} />
        </View>
        <View style={[styles.page, { width: pageWidth }]}>
          <HomeRecentMovements
            transactions={transactions}
            categories={categories}
            accounts={accounts}
            cards={cards}
            parties={parties}
          />
        </View>
      </ScrollView>

      <View style={styles.dots}>
        <View style={[styles.dot, page === 'cards' ? styles.dotActive : null]} />
        <View style={[styles.dot, page === 'movements' ? styles.dotActive : null]} />
      </View>
    </View>
  );
}

const styles = StyleSheet.create({
  wrap: {
    gap: 10,
    overflow: 'hidden',
  },
  tabs: {
    flexDirection: 'row',
    gap: 8,
  },
  tab: {
    flex: 1,
    alignItems: 'center',
    paddingVertical: 10,
    paddingHorizontal: 8,
    borderRadius: 12,
    borderWidth: 1,
    borderColor: colors.line,
    backgroundColor: colors.surface,
  },
  tabActive: {
    borderColor: colors.primary,
    backgroundColor: colors.chip,
  },
  tabLabel: {
    color: colors.muted,
    fontSize: 13,
    fontWeight: '700',
    textAlign: 'center',
  },
  tabLabelActive: {
    color: colors.primary,
    fontWeight: '800',
  },
  pager: {
    marginHorizontal: -space.screen,
  },
  pagerContent: {
    paddingHorizontal: space.screen,
  },
  page: {
    gap: 12,
  },
  dots: {
    flexDirection: 'row',
    justifyContent: 'center',
    gap: 6,
  },
  dot: {
    width: 6,
    height: 6,
    borderRadius: 3,
    backgroundColor: colors.line,
  },
  dotActive: {
    backgroundColor: colors.primary,
    width: 18,
  },
});