import { useState } from 'react';
import { router } from 'expo-router';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { errorMessage } from '../src/api/client';
import { useAuth } from '../src/auth/AuthProvider';
import { apiUrl } from '../src/config';
import { AuthFrame } from '../src/components/AuthFrame';
import { Button } from '../src/components/Button';
import { Field } from '../src/components/Field';
import { Notice } from '../src/components/Notice';
import { colors } from '../src/theme';

export default function LoginScreen() {
  const { signIn } = useAuth();
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);

  async function submit() {
    const trimmedEmail = email.trim();
    if (!trimmedEmail || !trimmedEmail.includes('@')) {
      setError('Informe um e-mail válido.');
      return;
    }
    if (!password) {
      setError('Senha é obrigatória.');
      return;
    }

    setSaving(true);
    setError(null);
    try {
      await signIn(trimmedEmail, password);
      router.replace('/');
    } catch (caught) {
      setError(errorMessage(caught));
    } finally {
      setSaving(false);
    }
  }

  return (
    <AuthFrame
      title="Bem-vindo de volta"
      subtitle="Entre para acompanhar saldo, receitas e despesas da sua conta."
    >
      {error ? <Notice tone="error" message={error} /> : null}
      {__DEV__ ? (
        <Text style={styles.apiHint}>
          API em uso: {apiUrl}. Demo local: demo@meufinanceiro.local / Demo#2026!
        </Text>
      ) : null}
      <Field
        label="E-mail"
        value={email}
        onChangeText={setEmail}
        placeholder="voce@email.com"
        keyboard="email-address"
        autoCapitalize="none"
      />
      <Field
        label="Senha"
        value={password}
        onChangeText={setPassword}
        placeholder="Sua senha"
        secure
        autoCapitalize="none"
      />
      <View style={styles.action}>
        <Button label={saving ? 'Entrando...' : 'Entrar'} onPress={() => void submit()} disabled={saving} />
      </View>
      <View style={styles.footer}>
        <Text style={styles.footerText}>Ainda não tem conta?</Text>
        <Pressable accessibilityRole="button" onPress={() => router.push('/register')} hitSlop={8}>
          <Text style={styles.footerLink}>Criar conta</Text>
        </Pressable>
      </View>
    </AuthFrame>
  );
}

const styles = StyleSheet.create({
  action: {
    marginTop: 4,
  },
  footer: {
    flexDirection: 'row',
    justifyContent: 'center',
    alignItems: 'center',
    gap: 6,
    minHeight: 44,
  },
  footerText: {
    color: colors.muted,
    fontSize: 15,
  },
  footerLink: {
    color: colors.primary,
    fontSize: 15,
    fontWeight: '800',
  },
  apiHint: {
    color: colors.muted,
    fontSize: 12,
    lineHeight: 17,
  },
});
