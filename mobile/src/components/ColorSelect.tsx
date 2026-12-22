import { useMemo, useState } from 'react';
import { Ionicons } from '@expo/vector-icons';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { defaultCardColor, resolveCardColor } from '../labels';
import { colors } from '../theme';

export type ColorOption = {
  value: string;
  label: string;
};

type Props = {
  label: string;
  value: string | null | undefined;
  options: ColorOption[];
  onChange: (value: string) => void;
};

const FALLBACK: ColorOption = { value: defaultCardColor(), label: 'Verde' };

export function ColorSelect({ label, value, options, onChange }: Props) {
  const [open, setOpen] = useState(false);
  const palette = options.length > 0 ? options : [FALLBACK];

  const resolvedValue = useMemo(() => resolveCardColor(value), [value]);

  const selected = useMemo(() => {
    const match = palette.find((item) => item.value.toUpperCase() === resolvedValue.toUpperCase());
    return match ?? palette[0] ?? FALLBACK;
  }, [palette, resolvedValue]);

  const swatchColor = selected.value || FALLBACK.value;

  return (
    <View style={styles.wrap}>
      <Text style={styles.label}>{label}</Text>
      <Pressable
        accessibilityRole="button"
        accessibilityState={{ expanded: open }}
        onPress={() => setOpen((current) => !current)}
        style={styles.trigger}
      >
        <View style={[styles.swatch, { backgroundColor: swatchColor }]} />
        <Text style={styles.triggerLabel}>{selected.label}</Text>
        <Ionicons name={open ? 'chevron-up' : 'chevron-down'} size={20} color={colors.muted} />
      </Pressable>
      {open ? (
        <View style={styles.menu}>
          {palette.map((option, index) => {
            const active = option.value.toUpperCase() === resolvedValue.toUpperCase();
            const optionColor = option.value || FALLBACK.value;
            return (
              <Pressable
                key={option.value}
                accessibilityRole="button"
                accessibilityState={{ selected: active }}
                onPress={() => {
                  onChange(optionColor);
                  setOpen(false);
                }}
                style={[
                  styles.option,
                  active ? styles.optionActive : null,
                  index === palette.length - 1 ? styles.optionLast : null,
                ]}
              >
                <View style={[styles.swatch, { backgroundColor: optionColor }]} />
                <Text style={[styles.optionLabel, active ? styles.optionLabelActive : null]}>
                  {option.label}
                </Text>
                {active ? <Ionicons name="checkmark" size={18} color={colors.primary} /> : null}
              </Pressable>
            );
          })}
        </View>
      ) : null}
    </View>
  );
}

const styles = StyleSheet.create({
  wrap: {
    gap: 8,
  },
  label: {
    color: colors.ink,
    fontSize: 14,
    fontWeight: '700',
  },
  trigger: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 10,
    minHeight: 48,
    borderRadius: 14,
    borderWidth: 1,
    borderColor: colors.line,
    backgroundColor: colors.surface,
    paddingHorizontal: 14,
  },
  swatch: {
    width: 18,
    height: 18,
    borderRadius: 9,
    borderWidth: 1,
    borderColor: 'rgba(0,0,0,0.08)',
  },
  triggerLabel: {
    flex: 1,
    color: colors.ink,
    fontSize: 16,
    fontWeight: '600',
  },
  menu: {
    borderRadius: 14,
    borderWidth: 1,
    borderColor: colors.line,
    backgroundColor: colors.surface,
    overflow: 'hidden',
  },
  option: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 10,
    paddingHorizontal: 14,
    paddingVertical: 12,
    borderBottomWidth: 1,
    borderBottomColor: colors.line,
  },
  optionLast: {
    borderBottomWidth: 0,
  },
  optionActive: {
    backgroundColor: colors.chip,
  },
  optionLabel: {
    flex: 1,
    color: colors.ink,
    fontSize: 15,
    fontWeight: '600',
  },
  optionLabelActive: {
    color: colors.primary,
    fontWeight: '800',
  },
});