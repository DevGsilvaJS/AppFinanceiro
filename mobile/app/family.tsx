import { useCallback } from 'react';
import { Ionicons } from '@expo/vector-icons';
import { router } from 'expo-router';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { listFamilyMembers } from '../src/api/finance';
import { useAuth } from '../src/auth/AuthProvider';
import { Button } from '../src/components/Button';
import { Notice } from '../src/components/Notice';
import { Screen } from '../src/components/Screen';
import { countLabel } from '../src/format';
import { useRemote } from '../src/hooks/useRemote';
import { labelOf, relationships } from '../src/labels';
import { colors } from '../src/theme';

export default function FamilyScreen() {
  const { user } = useAuth();
  const load = useCallback(() => listFamilyMembers(), []);
  const { data, error, loading, refreshing, refresh } = useRemote(load);
  const members = data ?? [];

  return (
    <Screen refreshing={refreshing} onRefresh={() => void refresh()}>
      <View style={styles.header}>
        <Pressable accessibilityRole="button" onPress={() => router.back()} hitSlop={8} style={styles.back}>
          <Ionicons name="chevron-back" size={18} color={colors.primary} />
          <Text style={styles.backText}>Início</Text>
        </Pressable>
        <Text style={styles.title}>Familiares</Text>
        <Text style={styles.subtitle}>
          {loading && !data
            ? 'Carregando perfis...'
            : `${countLabel(members.length, 'usuário ligado', 'usuários ligados')} à conta principal de ${user?.name ?? 'você'}`}
        </Text>
      </View>
      <Notice message="Cada familiar é um usuário ligado à conta principal deste login. O e-mail e a senha entram nessa mesma conta." />
      {error ? <Notice tone="error" message={error} /> : null}
      <Button label="Novo familiar" onPress={() => router.push('/family-member')} />
      {members.length === 0 && !loading ? (
        <Notice message="Nenhum familiar ainda. Cadastre o nome completo, o e-mail e a senha." />
      ) : null}
      {members.map((member) => {
        const initial = member.name.trim().charAt(0).toUpperCase();
        return (
          <Pressable
            key={member.id}
            accessibilityRole="button"
            onPress={() => router.push({ pathname: '/family-member', params: { id: member.id } })}
            style={styles.card}
          >
            <View style={styles.avatar}>
              <Text style={styles.initial}>{initial}</Text>
            </View>
            <View style={styles.body}>
              <Text style={styles.name}>{member.name}</Text>
              <Text style={styles.meta}>
                {labelOf(relationships, member.relationship)} · {member.email}
              </Text>
            </View>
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
    flexDirection: 'row',
    alignItems: 'center',
    gap: 12,
    backgroundColor: colors.surface,
    borderRadius: 18,
    borderWidth: 1,
    borderColor: colors.line,
    padding: 14,
  },
  avatar: {
    width: 44,
    height: 44,
    borderRadius: 22,
    backgroundColor: colors.chip,
    alignItems: 'center',
    justifyContent: 'center',
  },
  initial: {
    color: colors.primary,
    fontSize: 18,
    fontWeight: '800',
  },
  body: {
    flex: 1,
    gap: 2,
  },
  name: {
    color: colors.ink,
    fontSize: 17,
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
