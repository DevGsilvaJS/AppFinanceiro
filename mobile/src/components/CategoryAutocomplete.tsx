import { useEffect, useMemo, useRef, useState } from 'react';
import { Ionicons } from '@expo/vector-icons';
import { Pressable, ScrollView, StyleSheet, Text, TextInput, View } from 'react-native';
import { colors } from '../theme';

export type CategoryOption = {
  id: string;
  name: string;
  color?: string;
};

type Props = {
  label: string;
  categories: CategoryOption[];
  value: string;
  onChange: (categoryId: string) => void;
  placeholder?: string;
  actionLabel?: string;
  onAction?: () => void;
};

function normalize(text: string) {
  return text
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .toLocaleLowerCase('pt-BR')
    .trim();
}

export function CategoryAutocomplete({
  label,
  categories,
  value,
  onChange,
  placeholder = 'Digite para buscar',
  actionLabel,
  onAction,
}: Props) {
  const [open, setOpen] = useState(false);
  const [query, setQuery] = useState('');
  const blurTimer = useRef<ReturnType<typeof setTimeout> | null>(null);

  const selected = categories.find((item) => item.id === value);

  useEffect(() => {
    if (selected) {
      setQuery(selected.name);
    }
  }, [selected?.id, selected?.name]);

  const filtered = useMemo(() => {
    const term = normalize(query);
    if (!term) return categories;
    return categories.filter((item) => normalize(item.name).includes(term));
  }, [categories, query]);

  function clearBlurTimer() {
    if (blurTimer.current) {
      clearTimeout(blurTimer.current);
      blurTimer.current = null;
    }
  }

  function handleFocus() {
    clearBlurTimer();
    setOpen(true);
  }

  function handleBlur() {
    clearBlurTimer();
    blurTimer.current = setTimeout(() => setOpen(false), 160);
  }

  function handleChangeText(text: string) {
    setQuery(text);
    setOpen(true);
    if (selected && text !== selected.name) {
      onChange('');
    }
  }

  function pick(item: CategoryOption) {
    clearBlurTimer();
    onChange(item.id);
    setQuery(item.name);
    setOpen(false);
  }

  const showDropdown = open && (filtered.length > 0 || query.trim().length > 0);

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
      <View style={styles.fieldWrap}>
        <TextInput
          accessibilityLabel={label}
          value={query}
          onChangeText={handleChangeText}
          onFocus={handleFocus}
          onBlur={handleBlur}
          placeholder={placeholder}
          placeholderTextColor="#8AA099"
          autoCapitalize="words"
          autoCorrect={false}
          style={styles.input}
        />
        {selected?.color ? (
          <View style={[styles.swatch, { backgroundColor: selected.color }]} />
        ) : (
          <Ionicons name="search" size={18} color={colors.muted} style={styles.icon} />
        )}
        {showDropdown ? (
          <View style={styles.dropdown}>
            {filtered.length === 0 ? (
              <Text style={styles.empty}>Nenhuma categoria com esse nome.</Text>
            ) : (
              <ScrollView
                keyboardShouldPersistTaps="handled"
                nestedScrollEnabled
                style={styles.dropdownScroll}
              >
                {filtered.map((item) => {
                  const active = item.id === value;
                  return (
                    <Pressable
                      key={item.id}
                      accessibilityRole="button"
                      onPress={() => pick(item)}
                      style={[styles.option, active ? styles.optionActive : null]}
                    >
                      {item.color ? (
                        <View style={[styles.optionSwatch, { backgroundColor: item.color }]} />
                      ) : null}
                      <Text style={[styles.optionLabel, active ? styles.optionLabelActive : null]}>
                        {item.name}
                      </Text>
                    </Pressable>
                  );
                })}
              </ScrollView>
            )}
          </View>
        ) : null}
      </View>
    </View>
  );
}

const styles = StyleSheet.create({
  wrap: {
    gap: 8,
    zIndex: 1,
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
  fieldWrap: {
    position: 'relative',
    minHeight: 52,
    borderRadius: 14,
    borderWidth: 1,
    borderColor: '#E3ECE7',
    backgroundColor: '#F7FBF9',
    flexDirection: 'row',
    alignItems: 'center',
    paddingLeft: 16,
    paddingRight: 12,
  },
  input: {
    flex: 1,
    minHeight: 52,
    color: colors.ink,
    fontSize: 16,
    paddingVertical: 12,
  },
  icon: {
    marginLeft: 8,
  },
  swatch: {
    width: 14,
    height: 14,
    borderRadius: 7,
    marginLeft: 8,
  },
  dropdown: {
    position: 'absolute',
    left: 0,
    right: 0,
    top: '100%',
    marginTop: 6,
    backgroundColor: colors.surface,
    borderRadius: 14,
    borderWidth: 1,
    borderColor: colors.line,
    maxHeight: 220,
    overflow: 'hidden',
    shadowColor: '#143028',
    shadowOpacity: 0.12,
    shadowRadius: 12,
    shadowOffset: { width: 0, height: 6 },
    elevation: 8,
    zIndex: 20,
  },
  dropdownScroll: {
    maxHeight: 220,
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
  optionActive: {
    backgroundColor: colors.chip,
  },
  optionSwatch: {
    width: 12,
    height: 12,
    borderRadius: 6,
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
  empty: {
    color: colors.muted,
    fontSize: 14,
    padding: 14,
  },
});