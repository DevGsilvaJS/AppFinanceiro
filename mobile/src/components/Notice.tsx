import { StyleSheet, Text, View } from 'react-native';
import { colors } from '../theme';

type Props = {
  message: string;
  tone?: 'error' | 'info';
};

export function Notice({ message, tone = 'info' }: Props) {
  const error = tone === 'error';
  return (
    <View style={[styles.box, error ? styles.error : styles.info]}>
      <Text style={[styles.text, error ? styles.errorText : styles.infoText]}>{message}</Text>
    </View>
  );
}

const styles = StyleSheet.create({
  box: {
    borderRadius: 14,
    paddingHorizontal: 14,
    paddingVertical: 12,
  },
  error: {
    backgroundColor: colors.dangerSurface,
  },
  info: {
    backgroundColor: colors.chip,
  },
  text: {
    fontSize: 14,
    lineHeight: 20,
  },
  errorText: {
    color: colors.dangerInk,
  },
  infoText: {
    color: colors.ink,
  },
});
