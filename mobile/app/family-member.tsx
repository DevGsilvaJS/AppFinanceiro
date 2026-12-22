import { useCallback, useEffect, useState } from 'react';
import { Ionicons } from '@expo/vector-icons';
import { router, useLocalSearchParams } from 'expo-router';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { errorMessage } from '../src/api/client';
import { createFamilyMember, deleteFamilyMember, listFamilyMembers, updateFamilyMember } from '../src/api/finance';
import type { Relationship } from '../src/api/types';
import { useAuth } from '../src/auth/AuthProvider';
import { Button } from '../src/components/Button';
import { ChoiceGroup } from '../src/components/ChoiceGroup';
import { Field } from '../src/components/Field';
import { Notice } from '../src/components/Notice';
import { Screen } from '../src/components/Screen';
import { useRemote } from '../src/hooks/useRemote';
import { relationships } from '../src/labels';
import { passwordProblems } from '../src/password';
import { colors } from '../src/theme';

export default function FamilyMemberScreen() {
  const { user } = useAuth();
  const params = useLocalSearchParams<{ id?: string | string[] }>();
  const memberId = Array.isArray(params.id) ? params.id[0] : params.id;
  const editing = Boolean(memberId);
  const load = useCallback(async () => {
    if (!memberId) return null;
    const members = await listFamilyMembers();
    return members.find((member) => member.id === memberId) ?? null;
  }, [memberId]);
  const { data, error: loadError, loading } = useRemote(load);
  const [name, setName] = useState('');
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [passwordConfirmation, setPasswordConfirmation] = useState('');
  const [relationship, setRelationship] = useState<Relationship | ''>('');
  const [ready, setReady] = useState(!editing);
  const [error, setError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);
  const [confirmingDelete, setConfirmingDelete] = useState(false);

  useEffect(() => {
    if (!editing || !data || ready) return;
    setName(data.name);
    setEmail(data.email);
    setRelationship(data.relationship);
    setReady(true);
  }, [data, editing, ready]);

  async function submit() {
    const trimmed = name.trim();
    const trimmedEmail = email.trim();
    if (!trimmed) {
      setError('Nome completo é obrigatório.');
      return;
    }
    if (trimmed.length > 200) {
      setError('Nome completo deve ter no máximo 200 caracteres.');
      return;
    }
    if (!trimmedEmail || !trimmedEmail.includes('@')) {
      setError('Informe um e-mail válido.');
      return;
    }
    if (!relationship) {
      setError('Escolha o parentesco.');
      return;
    }
    const changingPassword = !editing || password.length > 0 || passwordConfirmation.length > 0;
    if (changingPassword) {
      const problems = passwordProblems(password);
      if (problems.length > 0) {
        setError(problems.join('\n'));
        return;
      }
      if (password !== passwordConfirmation) {
        setError('A confirmação da senha não confere.');
        return;
      }
    }

    setSaving(true);
    setError(null);
    try {
      const input = {
        name: trimmed,
        email: trimmedEmail,
        relationship,
        ...(changingPassword ? { password, passwordConfirmation } : {}),
      };
      if (memberId) await updateFamilyMember(memberId, input);
      else await createFamilyMember(input);
      router.back();
    } catch (caught) {
      setError(errorMessage(caught));
    } finally {
      setSaving(false);
    }
  }

  async function remove() {
    if (!memberId) return;
    setSaving(true);
    setError(null);
    try {
      await deleteFamilyMember(memberId);
      router.back();
    } catch (caught) {
      setConfirmingDelete(false);
      setError(errorMessage(caught));
    } finally {
      setSaving(false);
    }
  }

  return (
    <Screen>
      <View style={styles.header}>
        <Pressable accessibilityRole="button" onPress={() => router.back()} hitSlop={8} style={styles.back}>
          <Ionicons name="chevron-back" size={18} color={colors.primary} />
          <Text style={styles.backText}>Familiares</Text>
        </Pressable>
        <Text style={styles.title}>{editing ? 'Editar perfil' : 'Novo familiar'}</Text>
        <Text style={styles.subtitle}>
          Este usuário fica ligado à conta principal de {user?.name ?? 'você'}. A senha pede maiúscula, minúscula, número e símbolo.
        </Text>
      </View>
      {loadError ? <Notice tone="error" message={loadError} /> : null}
      {error ? <Notice tone="error" message={error} /> : null}
      {editing && loading && !data ? <Notice message="Carregando perfil..." /> : null}
      {editing && !loading && data === null ? (
        <Notice tone="error" message="Familiar não encontrado." />
      ) : null}
      <Field
        label="Nome completo"
        value={name}
        onChangeText={(text) => {
          setName(text);
          setConfirmingDelete(false);
        }}
        placeholder="Maria Silva"
        autoCapitalize="words"
      />
      <Field
        label="E-mail"
        value={email}
        onChangeText={setEmail}
        placeholder="maria@email.com"
        keyboard="email-address"
        autoCapitalize="none"
      />
      <Field
        label="Senha"
        value={password}
        onChangeText={setPassword}
        placeholder={editing ? 'Nova senha, se quiser trocar' : 'Senha forte'}
        secure
        autoCapitalize="none"
      />
      <Field
        label="Confirmação da senha"
        value={passwordConfirmation}
        onChangeText={setPasswordConfirmation}
        placeholder="Repita a senha"
        secure
        autoCapitalize="none"
      />
      {editing ? (
        <Text style={styles.hint}>Deixe a senha em branco para manter a atual.</Text>
      ) : null}
      <ChoiceGroup
        label="Parentesco"
        value={relationship}
        onChange={setRelationship}
        options={relationships}
      />
      <Button
        label={saving ? 'Salvando...' : editing ? 'Salvar perfil' : 'Cadastrar familiar'}
        onPress={() => void submit()}
        disabled={saving || (editing && !data)}
      />
      {editing && data ? (
        <Button
          label={confirmingDelete ? 'Confirmar exclusão' : 'Excluir perfil'}
          variant="danger"
          disabled={saving}
          onPress={() => {
            if (!confirmingDelete) {
              setConfirmingDelete(true);
              return;
            }
            void remove();
          }}
        />
      ) : null}
      <Button label="Cancelar" variant="secondary" onPress={() => router.back()} disabled={saving} />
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
  hint: {
    color: colors.muted,
    fontSize: 13,
    lineHeight: 18,
  },
});
