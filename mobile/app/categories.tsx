import { useCallback } from 'react';
import { Ionicons } from '@expo/vector-icons';
import { router } from 'expo-router';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { listCategories } from '../src/api/finance';
import type { EntryType } from '../src/api/types';
import { Button } from '../src/components/Button';
import { EditIcon } from '../src/components/EditIconButton';
import { Notice } from '../src/components/Notice';
import { Screen } from '../src/components/Screen';
import { countLabel } from '../src/format';
import { useRemote } from '../src/hooks/useRemote';
import { iconLabel } from '../src/labels';
import { colors } from '../src/theme';

export default function CategoriesScreen() {
  const load = useCallback(() => listCategories(), []);
  const { data, error, loading, refreshing, refresh } = useRemote(load);
  const categories = data ?? [];

  return (
    <Screen refreshing={refreshing} onRefresh={() => void refresh()}>
      <View style={styles.header}>
        <Pressable accessibilityRole="button" onPress={() => router.back()} hitSlop={8} style={styles.back}>
          <Ionicons name="chevron-back" size={18} color={colors.primary} />
          <Text style={styles.backText}>Início</Text>
        </Pressable>
        <Text style={styles.title}>Categorias</Text>
        <Text style={styles.subtitle}>
          {loading && !data
            ? 'Carregando categorias...'
            : countLabel(categories.length, 'cadastrada', 'cadastradas')}
        </Text>
      </View>
      {error ? <Notice tone="error" message={error} /> : null}
      <Button label="Nova categoria" onPress={() => router.push('/new-category')} />
      <CategoryGroup title="Receitas" type="Income" categories={categories} loading={loading} />
      <CategoryGroup title="Despesas" type="Expense" categories={categories} loading={loading} />
    </Screen>
  );
}

function CategoryGroup({
  title,
  type,
  categories,
  loading,
}: {
  title: string;
  type: EntryType;
  categories: Awaited<ReturnType<typeof listCategories>>;
  loading: boolean;
}) {
  const items = categories.filter((category) => category.type === type);

  return (
    <View style={styles.group}>
      <Text style={styles.groupTitle}>{title}</Text>
      {items.length === 0 && !loading ? <Notice message={`Nenhuma categoria de ${title.toLowerCase()}.`} /> : null}
      {items.map((category) => (
        <Pressable
          key={category.id}
          accessibilityRole="button"
          onPress={() => router.push({ pathname: '/new-category', params: { id: category.id } })}
          style={styles.card}
        >
          <View style={[styles.swatch, { backgroundColor: category.color }]} />
          <View style={styles.body}>
            <Text style={styles.name}>{category.name}</Text>
            <Text style={styles.meta}>{iconLabel(category.icon)}</Text>
          </View>
          {!category.isActive ? <Text style={styles.inactive}>Inativa</Text> : null}
          <EditIcon size={20} />
        </Pressable>
      ))}
    </View>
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
  },
  group: {
    gap: 10,
  },
  groupTitle: {
    color: colors.ink,
    fontSize: 18,
    fontWeight: '800',
  },
  card: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 12,
    backgroundColor: colors.surface,
    borderRadius: 16,
    borderWidth: 1,
    borderColor: colors.line,
    padding: 14,
  },
  swatch: {
    width: 16,
    height: 16,
    borderRadius: 8,
  },
  body: {
    flex: 1,
    gap: 2,
  },
  name: {
    color: colors.ink,
    fontSize: 16,
    fontWeight: '700',
  },
  meta: {
    color: colors.muted,
    fontSize: 13,
  },
  inactive: {
    color: colors.warning,
    fontWeight: '700',
  },
});