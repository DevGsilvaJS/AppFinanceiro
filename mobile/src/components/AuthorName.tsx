import { StyleSheet, Text, View } from 'react-native';
import { firstName } from '../format';
import { colors } from '../theme';

export function AuthorName({ name }: { name: string | null | undefined }) {
  const label = firstName(name);
  if (!label) return null;

  return (
    <View style={styles.chip} accessibilityLabel={`Cadastrado por ${label}`}>
      <Text style={styles.text}>Cadastrado por {label}</Text>
    </View>
  );
}

const styles = StyleSheet.create({
  chip: {
    alignSelf: 'flex-start',
    backgroundColor: colors.chip,
    borderRadius: 999,
    paddingHorizontal: 10,
    paddingVertical: 4,
  },
  text: {
    color: colors.primary,
    fontSize: 13,
    fontWeight: '700',
  },
});
