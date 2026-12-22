import { Pressable, StyleSheet, Text, View } from 'react-native';
import { colors } from '../theme';

type Option<T extends string> = {
  value: T;
  label: string;
  color?: string;
};

type Props<T extends string> = {
  label: string;
  value: T;
  options: Option<T>[];
  onChange: (value: T) => void;
  actionLabel?: string;
  onAction?: () => void;
};

export function ChoiceGroup<T extends string>({
  label,
  value,
  options,
  onChange,
  actionLabel,
  onAction,
}: Props<T>) {
  return (
    <View style={styles.wrap}>
      <View style={styles.labelRow}>
        <Text style={styles.label}>{label}</Text>
        {actionLabel && onAction ? (
          <Pressable accessibilityRole="button" onPress={onAction} hitSlop={8}>
            <Text style={styles.action}>{actionLabel}</Text>
          </Pressable>
        ) : null}
      </View>
      <View style={styles.row}>
        {options.map((option) => {
          const selected = option.value === value;
          return (
            <Pressable
              key={option.value}
              accessibilityRole="button"
              accessibilityState={{ selected }}
              onPress={() => onChange(option.value)}
              style={[styles.choice, selected ? styles.selected : null]}
            >
              {option.color ? <View style={[styles.swatch, { backgroundColor: option.color }]} /> : null}
              <Text style={[styles.choiceLabel, selected ? styles.selectedLabel : null]}>{option.label}</Text>
            </Pressable>
          );
        })}
      </View>
    </View>
  );
}

const styles = StyleSheet.create({
  wrap: {
    gap: 8,
  },
  labelRow: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    gap: 12,
  },
  label: {
    color: colors.ink,
    fontSize: 14,
    fontWeight: '700',
  },
  action: {
    color: colors.primary,
    fontSize: 14,
    fontWeight: '800',
  },
  row: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    gap: 8,
  },
  choice: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 8,
    minHeight: 40,
    borderRadius: 999,
    borderWidth: 1,
    borderColor: colors.line,
    backgroundColor: colors.surface,
    paddingHorizontal: 12,
  },
  selected: {
    backgroundColor: colors.chip,
    borderColor: colors.primary,
  },
  choiceLabel: {
    color: colors.ink,
    fontSize: 14,
    fontWeight: '600',
  },
  selectedLabel: {
    color: colors.primary,
  },
  swatch: {
    width: 12,
    height: 12,
    borderRadius: 6,
  },
});
