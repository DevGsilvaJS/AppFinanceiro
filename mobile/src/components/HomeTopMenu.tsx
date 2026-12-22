import { useState } from 'react';
import { Ionicons } from '@expo/vector-icons';
import { router } from 'expo-router';
import { Modal, Pressable, StyleSheet, Text, View } from 'react-native';
import { useSafeAreaInsets } from 'react-native-safe-area-context';
import { colors, space } from '../theme';

export function HomeTopMenu() {
  const insets = useSafeAreaInsets();
  const [open, setOpen] = useState(false);

  function navigate(path: '/family' | '/new-account' | '/categories' | '/projection') {
    setOpen(false);
    if (path === '/new-account') {
      router.push({ pathname: '/new-account', params: { type: 'Checking' } });
      return;
    }
    router.push(path);
  }

  return (
    <>
      <Pressable
        style={styles.trigger}
        onPress={() => setOpen(true)}
        accessibilityRole="button"
        accessibilityLabel="Abrir menu"
      >
        <Ionicons name="ellipsis-vertical" size={22} color={colors.ink} />
      </Pressable>
      <Modal visible={open} transparent animationType="fade" onRequestClose={() => setOpen(false)}>
        <Pressable style={styles.backdrop} onPress={() => setOpen(false)}>
          <Pressable
            style={[styles.panel, { marginTop: insets.top + 8, marginRight: space.screen }]}
            onPress={(event) => event.stopPropagation()}
          >
            <Pressable style={styles.item} onPress={() => navigate('/family')}>
              <Text style={styles.itemLabel}>Familiares</Text>
            </Pressable>
            <View style={styles.divider} />
            <Pressable style={styles.item} onPress={() => navigate('/new-account')}>
              <Text style={styles.itemLabel}>Contas correntes</Text>
            </Pressable>
            <View style={styles.divider} />
            <Pressable style={styles.item} onPress={() => navigate('/categories')}>
              <Text style={styles.itemLabel}>Categorias</Text>
            </Pressable>
            <View style={styles.divider} />
            <Pressable style={styles.item} onPress={() => navigate('/projection')}>
              <Text style={styles.itemLabel}>Projeção</Text>
            </Pressable>
          </Pressable>
        </Pressable>
      </Modal>
    </>
  );
}

const styles = StyleSheet.create({
  trigger: {
    width: 48,
    height: 48,
    borderRadius: 24,
    alignItems: 'center',
    justifyContent: 'center',
    backgroundColor: colors.surface,
    borderWidth: 1,
    borderColor: colors.line,
    shadowColor: '#143028',
    shadowOpacity: 0.14,
    shadowRadius: 10,
    shadowOffset: { width: 0, height: 4 },
    elevation: 6,
  },
  backdrop: {
    flex: 1,
    backgroundColor: 'rgba(20, 48, 40, 0.28)',
    alignItems: 'flex-end',
  },
  panel: {
    minWidth: 220,
    backgroundColor: colors.surface,
    borderRadius: 16,
    borderWidth: 1,
    borderColor: colors.line,
    overflow: 'hidden',
    shadowColor: '#143028',
    shadowOpacity: 0.12,
    shadowRadius: 16,
    shadowOffset: { width: 0, height: 8 },
    elevation: 8,
  },
  item: {
    paddingHorizontal: 18,
    paddingVertical: 14,
  },
  itemLabel: {
    color: colors.ink,
    fontSize: 16,
    fontWeight: '700',
  },
  divider: {
    height: 1,
    backgroundColor: colors.line,
  },
});