import { useCallback, useEffect, useState } from 'react';
import { router, useLocalSearchParams } from 'expo-router';
import { StyleSheet, Text } from 'react-native';
import { errorMessage } from '../src/api/client';
import { createCategory, deleteCategory, listCategories, updateCategory } from '../src/api/finance';
import type { EntryType } from '../src/api/types';
import { Button } from '../src/components/Button';
import { ChoiceGroup } from '../src/components/ChoiceGroup';
import { Field } from '../src/components/Field';
import { Notice } from '../src/components/Notice';
import { Screen } from '../src/components/Screen';
import { useRemote } from '../src/hooks/useRemote';
import { categoryColors, categoryIcons, entryTypes } from '../src/labels';
import { colors } from '../src/theme';

const statusOptions = [
  { value: 'active', label: 'Ativa' },
  { value: 'inactive', label: 'Inativa' },
];

export default function NewCategoryScreen() {
  const params = useLocalSearchParams<{ type?: string | string[]; id?: string | string[] }>();
  const categoryId = Array.isArray(params.id) ? params.id[0] : params.id;
  const requestedType = Array.isArray(params.type) ? params.type[0] : params.type;
  const editing = Boolean(categoryId);

  const load = useCallback(async () => {
    if (!categoryId) return null;
    const items = await listCategories();
    return items.find((item) => item.id === categoryId) ?? null;
  }, [categoryId]);
  const { data, error: loadError } = useRemote(load);

  const [name, setName] = useState('');
  const [type, setType] = useState<EntryType>(requestedType === 'Income' ? 'Income' : 'Expense');
  const [color, setColor] = useState(categoryColors[0].value);
  const [icon, setIcon] = useState(categoryIcons[0].id);
  const [status, setStatus] = useState<'active' | 'inactive'>('active');
  const [ready, setReady] = useState(!editing);
  const [error, setError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);
  const [confirmingDelete, setConfirmingDelete] = useState(false);

  useEffect(() => {
    if (!editing || !data || ready) return;
    setName(data.name);
    setType(data.type);
    setColor(data.color);
    setIcon(data.icon);
    setStatus(data.isActive ? 'active' : 'inactive');
    setReady(true);
  }, [data, editing, ready]);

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
      if (categoryId) {
        await updateCategory(categoryId, {
          name: trimmed,
          color,
          icon,
          isActive: status === 'active',
        });
      } else {
        await createCategory({ name: trimmed, type, color, icon });
      }
      router.back();
    } catch (caught) {
      setError(errorMessage(caught));
    } finally {
      setSaving(false);
    }
  }

  async function remove() {
    if (!categoryId) return;
    if (!confirmingDelete) {
      setConfirmingDelete(true);
      return;
    }
    setSaving(true);
    setError(null);
    try {
      await deleteCategory(categoryId);
      router.back();
    } catch (caught) {
      setError(errorMessage(caught));
      setConfirmingDelete(false);
    } finally {
      setSaving(false);
    }
  }

  return (
    <Screen>
      <Text style={styles.kicker}>{editing ? 'Editar categoria' : 'Nova categoria'}</Text>
      <Text style={styles.title}>{editing ? 'Atualizar classificação' : 'Classifique o movimento'}</Text>
      {loadError ? <Notice tone="error" message={loadError} /> : null}
      {error ? <Notice tone="error" message={error} /> : null}
      <>
          <Field label="Nome" value={name} onChangeText={setName} placeholder="Mercado" />
          {editing ? (
            <Notice message="O tipo não pode ser alterado após o cadastro." />
          ) : (
            <ChoiceGroup label="Tipo" value={type} options={entryTypes} onChange={setType} />
          )}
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
          {editing ? (
            <ChoiceGroup label="Situação" value={status} onChange={(value) => setStatus(value as 'active' | 'inactive')} options={statusOptions} />
          ) : null}
          {editing ? (
            <Notice message="Categorias inativas não aparecem ao lançar movimentações." />
          ) : null}
          <Button
            label={saving ? 'Salvando...' : editing ? 'Salvar alterações' : 'Cadastrar categoria'}
            onPress={() => void submit()}
            disabled={saving || (editing && !ready)}
          />
          {editing ? (
            <Button
              label={confirmingDelete ? 'Confirmar exclusão' : 'Excluir categoria'}
              variant="secondary"
              disabled={saving}
              onPress={() => void remove()}
            />
          ) : null}
          {editing && confirmingDelete ? (
            <Notice tone="error" message="Só é possível excluir categorias sem movimentações ou fixos vinculados." />
          ) : null}
          <Button label="Cancelar" variant="secondary" onPress={() => router.back()} />
      </>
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