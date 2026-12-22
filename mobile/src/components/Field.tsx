import { useState } from 'react';
import { Pressable, StyleSheet, Text, TextInput, View } from 'react-native';
import { maskMoney } from '../format';
import { colors } from '../theme';

type Props = {
  label: string;
  value: string;
  onChangeText: (value: string) => void;
  placeholder?: string;
  keyboard?: 'default' | 'decimal-pad' | 'number-pad' | 'email-address';
  secure?: boolean;
  autoCapitalize?: 'none' | 'words' | 'sentences';
  multiline?: boolean;
  money?: boolean;
  allowNegative?: boolean;
  editable?: boolean;
};

export function Field({
  label,
  value,
  onChangeText,
  placeholder,
  keyboard = 'default',
  secure = false,
  autoCapitalize = 'sentences',
  multiline = false,
  money = false,
  allowNegative = false,
  editable = true,
}: Props) {
  const [revealed, setRevealed] = useState(false);
  const hidden = secure && !revealed;

  function change(text: string) {
    onChangeText(money ? maskMoney(text, { allowNegative }) : text);
  }

  function toggleSign() {
    if (value.trim().startsWith('-')) {
      onChangeText(maskMoney(value.replace('-', '')));
      return;
    }
    onChangeText(maskMoney(`-${value || '0'}`, { allowNegative: true }));
  }

  return (
    <View style={styles.wrap}>
      <View style={styles.labelRow}>
        <Text style={styles.label}>{label}</Text>
        {secure ? (
          <Pressable
            accessibilityRole="button"
            accessibilityLabel={revealed ? 'Ocultar senha' : 'Mostrar senha'}
            onPress={() => setRevealed((current) => !current)}
            hitSlop={8}
          >
            <Text style={styles.toggle}>{revealed ? 'Ocultar' : 'Mostrar'}</Text>
          </Pressable>
        ) : null}
      </View>
      <View style={[styles.box, multiline ? styles.multiline : null]}>
        {money && allowNegative ? (
          <Pressable
            accessibilityRole="button"
            accessibilityLabel={value.trim().startsWith('-') ? 'Tornar positivo' : 'Tornar negativo'}
            onPress={toggleSign}
            hitSlop={8}
            style={styles.sign}
          >
            <Text style={styles.signText}>{value.trim().startsWith('-') ? '−' : '+'}</Text>
          </Pressable>
        ) : null}
        {money ? <Text style={styles.prefix}>R$</Text> : null}
        <TextInput
          accessibilityLabel={label}
          value={value}
          onChangeText={change}
          placeholder={placeholder}
          placeholderTextColor="#8AA099"
          keyboardType={money ? 'number-pad' : keyboard}
          secureTextEntry={hidden}
          editable={editable}
          autoCapitalize={autoCapitalize}
          autoCorrect={!hidden && keyboard !== 'email-address'}
          multiline={multiline}
          selectTextOnFocus={money}
          style={[styles.input, multiline ? styles.multilineInput : null]}
        />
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
  },
  label: {
    color: colors.ink,
    fontSize: 14,
    fontWeight: '700',
  },
  toggle: {
    color: colors.primary,
    fontSize: 13,
    fontWeight: '800',
  },
  box: {
    minHeight: 52,
    borderRadius: 14,
    borderWidth: 1,
    borderColor: '#E3ECE7',
    backgroundColor: '#F7FBF9',
    flexDirection: 'row',
    alignItems: 'center',
    paddingHorizontal: 16,
  },
  sign: {
    minWidth: 28,
    marginRight: 8,
  },
  signText: {
    color: colors.ink,
    fontSize: 18,
    fontWeight: '800',
  },
  prefix: {
    color: colors.muted,
    fontSize: 16,
    fontWeight: '800',
    marginRight: 8,
  },
  input: {
    flex: 1,
    minHeight: 52,
    color: colors.ink,
    fontSize: 16,
    paddingVertical: 12,
  },
  multiline: {
    minHeight: 96,
    alignItems: 'flex-start',
  },
  multilineInput: {
    minHeight: 96,
    textAlignVertical: 'top',
  },
});
