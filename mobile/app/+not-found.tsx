import { router } from 'expo-router';
import { StyleSheet, Text } from 'react-native';
import { Button } from '../src/components/Button';
import { Screen } from '../src/components/Screen';
import { colors } from '../src/theme';

export default function NotFoundScreen() {
  return (
    <Screen>
      <Text style={styles.title}>Página não encontrada</Text>
      <Button label="Voltar ao início" onPress={() => router.replace('/')} />
    </Screen>
  );
}

const styles = StyleSheet.create({
  title: {
    color: colors.ink,
    fontSize: 28,
    fontWeight: '800',
  },
});
