import { useState } from 'react';
import { router } from 'expo-router';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { errorMessage } from '../src/api/client';
import { useAuth } from '../src/auth/AuthProvider';
import { AuthFrame } from '../src/components/AuthFrame';
import { Button } from '../src/components/Button';
import { Field } from '../src/components/Field';
import { Notice } from '../src/components/Notice';
import { passwordProblems } from '../src/password';
import { colors } from '../src/theme';

export default function RegisterScreen() {
  const { signUp } = useAuth();
  const [fullName, setFullName] = useState('');
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [passwordConfirmation, setPasswordConfirmation] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);

  async function submit() {
    const name = fullName.trim();
    const trimmedEmail = email.trim();
    if (!name) {
      setError('Nome completo é obrigatório.');
      return;
    }
    if (name.length > 200) {
      setError('Nome completo deve ter no máximo 200 caracteres.');
      return;
    }
    if (!trimmedEmail || !trimmedEmail.includes('@')) {
      setError('Informe um e-mail válido.');
      return;
    }
    const problems = passwordProblems(password);
    if (problems.length > 0) {
      setError(problems.join('\n'));
      return;
    }
    if (password !== passwordConfirmation) {
      setError('A confirmação da senha não confere.');
      return;
    }

    setSaving(true);
    setError(null);
    try {
      await signUp({
        fullName: name,
        email: trimmedEmail,
        password,
        passwordConfirmation,
      });
      router.replace('/');
    } catch (caught) {
      setError(errorMessage(caught));
    } finally {
      setSaving(false);
    }
  }

  return (
    <AuthFrame
      title="Crie sua conta"
      subtitle="Um espaço só seu. A senha pede maiúscula, minúscula, número e símbolo."
    >
      {error ? <Notice tone="error" message={error} /> : null}
      <Field
        label="Nome completo"
        value={fullName}
        onChangeText={setFullName}
        placeholder="Ana Silva"
        autoCapitalize="words"
      />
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
        placeholder="Senha forte"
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
      <View style={styles.action}>
        <Button label={saving ? 'Cadastrando...' : 'Cadastrar'} onPress={() => void submit()} disabled={saving} />
      </View>
      <View style={styles.footer}>
        <Text style={styles.footerText}>Já tem conta?</Text>
        <Pressable accessibilityRole="button" onPress={() => router.replace('/login')} hitSlop={8}>
          <Text style={styles.footerLink}>Entrar</Text>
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
});
