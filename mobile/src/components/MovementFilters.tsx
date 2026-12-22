import { useMemo, useState } from 'react';
import { Ionicons } from '@expo/vector-icons';
import { Modal, Pressable, StyleSheet, Text, View } from 'react-native';
import type { EntryType } from '../api/types';
import { parseBrazilianDate, todayInput, type TransactionPeriodFilter } from '../format';
import { colors, space } from '../theme';
import { Button } from './Button';
import { Field } from './Field';

export type MovementTypeFilter = 'All' | EntryType;

const periodOptions: { value: TransactionPeriodFilter; label: string }[] = [
  { value: 'Day', label: 'Dia' },
  { value: 'Last7', label: 'Últimos 7 dias' },
  { value: 'Last15', label: 'Últimos 15 dias' },
  { value: 'CurrentMonth', label: 'Mês atual' },
  { value: 'Custom', label: 'Personalizado' },
];

const typeOptions: { value: MovementTypeFilter; label: string }[] = [
  { value: 'All', label: 'Todas' },
  { value: 'Income', label: 'Receitas' },
  { value: 'Expense', label: 'Despesas' },
];

type Props = {
  periodFilter: TransactionPeriodFilter;
  onPeriodChange: (value: TransactionPeriodFilter) => void;
  customStart: string;
  customEnd: string;
  onCustomStartChange: (value: string) => void;
  onCustomEndChange: (value: string) => void;
  typeFilter: MovementTypeFilter;
  onTypeFilterChange: (value: MovementTypeFilter) => void;
};

export function periodFilterLabel(
  period: TransactionPeriodFilter,
  customStart: string,
  customEnd: string,
) {
  if (period === 'Custom' && customStart && customEnd) {
    return `${customStart} – ${customEnd}`;
  }
  return periodOptions.find((item) => item.value === period)?.label ?? 'Período';
}

export function MovementFilters({
  periodFilter,
  onPeriodChange,
  customStart,
  customEnd,
  onCustomStartChange,
  onCustomEndChange,
  typeFilter,
  onTypeFilterChange,
}: Props) {
  const [periodOpen, setPeriodOpen] = useState(false);
  const [draftPeriod, setDraftPeriod] = useState(periodFilter);
  const [draftStart, setDraftStart] = useState(customStart);
  const [draftEnd, setDraftEnd] = useState(customEnd);

  function openPeriodSheet() {
    setDraftPeriod(periodFilter);
    setDraftStart(customStart);
    setDraftEnd(customEnd);
    setPeriodOpen(true);
  }

  function applyPeriod() {
    onPeriodChange(draftPeriod);
    onCustomStartChange(draftStart);
    onCustomEndChange(draftEnd);
    setPeriodOpen(false);
  }

  function pickPeriod(value: TransactionPeriodFilter) {
    setDraftPeriod(value);
    if (value === 'Custom' && !draftStart && !draftEnd) {
      const today = todayInput();
      setDraftStart(today);
      setDraftEnd(today);
    }
    if (value !== 'Custom') {
      onPeriodChange(value);
      setPeriodOpen(false);
    }
  }

  const draftCustomInvalid = useMemo(() => {
    if (draftPeriod !== 'Custom') return false;
    if (!draftStart.trim() || !draftEnd.trim()) return true;
    const start = parseBrazilianDate(draftStart);
    const end = parseBrazilianDate(draftEnd);
    return !start || !end || start > end;
  }, [draftPeriod, draftStart, draftEnd]);

  return (
    <>
      <View style={styles.card}>
        <Pressable
          accessibilityRole="button"
          accessibilityLabel="Alterar período"
          onPress={openPeriodSheet}
          style={styles.periodTrigger}
        >
          <View style={styles.periodIcon}>
            <Ionicons name="calendar-outline" size={18} color={colors.primary} />
          </View>
          <View style={styles.periodText}>
            <Text style={styles.periodKicker}>Período</Text>
            <Text style={styles.periodValue} numberOfLines={1}>
              {periodFilterLabel(periodFilter, customStart, customEnd)}
            </Text>
          </View>
          <Ionicons name="chevron-down" size={18} color={colors.muted} />
        </Pressable>

        <View style={styles.divider} />

        <View style={styles.typeRow}>
          {typeOptions.map((option) => {
            const selected = option.value === typeFilter;
            return (
              <Pressable
                key={option.value}
                accessibilityRole="button"
                accessibilityState={{ selected }}
                onPress={() => onTypeFilterChange(option.value)}
                style={[styles.typeChip, selected ? styles.typeChipOn : null]}
              >
                <Text style={[styles.typeChipLabel, selected ? styles.typeChipLabelOn : null]}>
                  {option.label}
                </Text>
              </Pressable>
            );
          })}
        </View>
      </View>

      <Modal visible={periodOpen} transparent animationType="slide" onRequestClose={() => setPeriodOpen(false)}>
        <Pressable style={styles.backdrop} onPress={() => setPeriodOpen(false)}>
          <Pressable style={styles.sheet} onPress={(event) => event.stopPropagation()}>
            <View style={styles.handle} />
            <Text style={styles.sheetTitle}>Período</Text>
            {periodOptions.map((option) => {
              const selected = option.value === draftPeriod;
              return (
                <Pressable
                  key={option.value}
                  accessibilityRole="button"
                  onPress={() => pickPeriod(option.value)}
                  style={[styles.sheetOption, selected ? styles.sheetOptionOn : null]}
                >
                  <Text style={[styles.sheetOptionLabel, selected ? styles.sheetOptionLabelOn : null]}>
                    {option.label}
                  </Text>
                  {selected ? <Ionicons name="checkmark" size={20} color={colors.primary} /> : null}
                </Pressable>
              );
            })}
            {draftPeriod === 'Custom' ? (
              <View style={styles.customBox}>
                <Field
                  label="Data inicial"
                  value={draftStart}
                  onChangeText={setDraftStart}
                  placeholder="DD/MM/AAAA"
                />
                <Field
                  label="Data final"
                  value={draftEnd}
                  onChangeText={setDraftEnd}
                  placeholder="DD/MM/AAAA"
                />
                {draftCustomInvalid ? (
                  <Text style={styles.customError}>
                    Use datas válidas (DD/MM/AAAA) com início antes do fim.
                  </Text>
                ) : null}
                <Button
                  label="Aplicar período"
                  disabled={draftCustomInvalid}
                  onPress={applyPeriod}
                />
              </View>
            ) : null}
          </Pressable>
        </Pressable>
      </Modal>
    </>
  );
}

const styles = StyleSheet.create({
  card: {
    backgroundColor: colors.surface,
    borderRadius: space.radius,
    borderWidth: 1,
    borderColor: colors.line,
    overflow: 'hidden',
  },
  periodTrigger: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 12,
    paddingHorizontal: 14,
    paddingVertical: 12,
  },
  periodIcon: {
    width: 36,
    height: 36,
    borderRadius: 12,
    backgroundColor: colors.chip,
    alignItems: 'center',
    justifyContent: 'center',
  },
  periodText: {
    flex: 1,
    gap: 2,
  },
  periodKicker: {
    color: colors.muted,
    fontSize: 11,
    fontWeight: '800',
    letterSpacing: 0.5,
    textTransform: 'uppercase',
  },
  periodValue: {
    color: colors.ink,
    fontSize: 16,
    fontWeight: '800',
  },
  divider: {
    height: 1,
    backgroundColor: colors.line,
  },
  typeRow: {
    flexDirection: 'row',
    padding: 6,
    gap: 6,
  },
  typeChip: {
    flex: 1,
    minHeight: 38,
    borderRadius: 12,
    alignItems: 'center',
    justifyContent: 'center',
    paddingHorizontal: 6,
  },
  typeChipOn: {
    backgroundColor: colors.chip,
  },
  typeChipLabel: {
    color: colors.muted,
    fontSize: 13,
    fontWeight: '700',
  },
  typeChipLabelOn: {
    color: colors.primary,
    fontWeight: '800',
  },
  backdrop: {
    flex: 1,
    backgroundColor: 'rgba(20, 48, 40, 0.35)',
    justifyContent: 'flex-end',
  },
  sheet: {
    backgroundColor: colors.surface,
    borderTopLeftRadius: 24,
    borderTopRightRadius: 24,
    paddingHorizontal: space.screen,
    paddingBottom: 28,
    paddingTop: 10,
    gap: 4,
    maxHeight: '88%',
  },
  handle: {
    alignSelf: 'center',
    width: 40,
    height: 4,
    borderRadius: 2,
    backgroundColor: colors.line,
    marginBottom: 12,
  },
  sheetTitle: {
    color: colors.ink,
    fontSize: 20,
    fontWeight: '800',
    marginBottom: 8,
  },
  sheetOption: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    paddingVertical: 14,
    paddingHorizontal: 12,
    borderRadius: 14,
  },
  sheetOptionOn: {
    backgroundColor: colors.chip,
  },
  sheetOptionLabel: {
    color: colors.ink,
    fontSize: 16,
    fontWeight: '600',
  },
  sheetOptionLabelOn: {
    color: colors.primary,
    fontWeight: '800',
  },
  customBox: {
    marginTop: 8,
    gap: 10,
    paddingTop: 8,
    borderTopWidth: 1,
    borderTopColor: colors.line,
  },
  customError: {
    color: colors.expense,
    fontSize: 13,
    fontWeight: '700',
    lineHeight: 18,
  },
});