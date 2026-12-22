import { Ionicons } from '@expo/vector-icons';
import { Pressable, StyleSheet } from 'react-native';
import { colors } from '../theme';

type Props = {
  onPress: () => void;
  accessibilityLabel?: string;
  size?: number;
};

export function ViewDetailIcon({ size = 22 }: { size?: number }) {
  return <Ionicons name="eye-outline" size={size} color={colors.primary} />;
}

export function ViewDetailIconButton({
  onPress,
  accessibilityLabel = 'Ver detalhamento',
  size = 22,
}: Props) {
  return (
    <Pressable
      accessibilityRole="button"
      accessibilityLabel={accessibilityLabel}
      hitSlop={10}
      onPress={onPress}
      style={({ pressed }) => [styles.btn, pressed ? styles.btnPressed : null]}
    >
      <ViewDetailIcon size={size} />
    </Pressable>
  );
}

const styles = StyleSheet.create({
  btn: {
    padding: 4,
    borderRadius: 8,
  },
  btnPressed: {
    backgroundColor: colors.chip,
  },
});