import { useState } from 'react';
import { router, useLocalSearchParams } from 'expo-router';
import { StyleSheet, Text } from 'react-native';
import { errorMessage } from '../src/api/client';
import { createCategory } from '../src/api/finance';
import type { EntryType } from '../src/api/types';
import { Button } from '../src/components/Button';
import { ChoiceGroup } from '../src/components/ChoiceGroup';
import { Field } from '../src/components/Field';
import { Notice } from '../src/components/Notice';
import { Screen } from '../src/components/Screen';
import { categoryColors, categoryIcons, entryTypes } from '../src/labels';
import { colors } from '../src/theme';

export default function NewCategoryScreen() {
  const params = useLocalSearchParams<{ type?: string | string[] }>();
  const requestedType = Array.isArray(params.type) ? params.type[0] : params.type;
  const [name, setName] = useState('');
  const [type, setType] = useState<EntryType>(requestedType === 'Income' ? 'Income' : 'Expense');
  const [color, setColor] = useState(categoryColors[0].value);
  const [icon, setIcon] = useState(categoryIcons[0].id);
  const [error, setError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);

  async function submit() {
    const trimmed = name.trim();
    if (!trimmed) {
      setError('Nome é obrigatório.');
      return;
    }
    if (trimmed.length > 80) {
      setError('Nome deve ter no máximo 80 caracteres.');
      return;
    }

    setSaving(true);
    setError(null);
    try {
      await createCategory({
        name: trimmed,
        type,
        color,
        icon,
      });
      router.back();
    } catch (caught) {
      setError(errorMessage(caught));
    } finally {
      setSaving(false);
    }
  }

  return (
    <Screen>
      <Text style={styles.kicker}>Nova categoria</Text>
      <Text style={styles.title}>Classifique o movimento</Text>
      {error ? <Notice tone="error" message={error} /> : null}
      <Field label="Nome" value={name} onChangeText={setName} placeholder="Mercado" />
      <ChoiceGroup label="Tipo" value={type} options={entryTypes} onChange={setType} />
      <ChoiceGroup
        label="Cor"
        value={color}
        onChange={setColor}
        options={categoryColors.map((item) => ({
          value: item.value,
          label: item.label,
          color: item.value,
        }))}
      />
      <ChoiceGroup
        label="Ícone"
        value={icon}
        onChange={setIcon}
        options={categoryIcons.map((item) => ({ value: item.id, label: item.label }))}
      />
      <Button
        label={saving ? 'Salvando...' : 'Cadastrar categoria'}
        onPress={() => void submit()}
        disabled={saving}
      />
      <Button label="Cancelar" variant="secondary" onPress={() => router.back()} />
    </Screen>
  );
}

const styles = StyleSheet.create({
  kicker: {
    color: colors.primary,
    fontSize: 13,
    fontWeight: '800',
    textTransform: 'uppercase',
  },
  title: {
    color: colors.ink,
    fontSize: 32,
    fontWeight: '800',
  },
});
