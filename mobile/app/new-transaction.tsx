import { ReactNode, useCallback, useEffect, useRef, useState } from 'react';
import { Ionicons } from '@expo/vector-icons';
import { router, useLocalSearchParams } from 'expo-router';
import { Pressable, StyleSheet, Text, TextInput, useWindowDimensions, View } from 'react-native';
import { errorMessage } from '../src/api/client';
import {
  createThirdParty,
  createTransaction,
  listAccounts,
  listCategories,
  listCreditCards,
  listThirdParties,
} from '../src/api/finance';
import type { EntryType, TransactionStatus } from '../src/api/types';
import { Button } from '../src/components/Button';
import { ChoiceGroup } from '../src/components/ChoiceGroup';
import { Field } from '../src/components/Field';
import { Notice } from '../src/components/Notice';
import { Screen } from '../src/components/Screen';
import { formatMoney, maskMoney, parseBrazilianDate, parseMoney, splitInstallments, todayInput, toUtcNoon } from '../src/format';
import { useRemote } from '../src/hooks/useRemote';
import { entryTypes, transactionStatuses } from '../src/labels';
import { colors } from '../src/theme';

type Funding = 'Account' | 'Card';
type Payment = 'Sight' | 'Installment';
type Payer = 'Mine' | 'Other';
type Recurrence = 'Once' | 'Fixed';

export default function NewTransactionScreen() {
  const params = useLocalSearchParams<{ creditCardId?: string | string[] }>();
  const requestedCard = Array.isArray(params.creditCardId) ? params.creditCardId[0] : params.creditCardId;
  const { width } = useWindowDimensions();
  const wide = width >= 720;
  const load = useCallback(async () => {
    const [accounts, categories, cards, parties] = await Promise.all([
      listAccounts(),
      listCategories(),
      listCreditCards(),
      listThirdParties(),
    ]);
    return { accounts, categories, cards, parties };
  }, []);
  const { data, error: loadError, loading } = useRemote(load);
  const [description, setDescription] = useState('');
  const [amount, setAmount] = useState('');
  const [type, setType] = useState<EntryType>('Expense');
  const [accountId, setAccountId] = useState('');
  const [categoryId, setCategoryId] = useState('');
  const [funding, setFunding] = useState<Funding>(requestedCard ? 'Card' : 'Account');
  const [cardId, setCardId] = useState(requestedCard ?? '');
  const [payment, setPayment] = useState<Payment>('Sight');
  const [payer, setPayer] = useState<Payer>('Mine');
  const [personName, setPersonName] = useState('');
  const [installmentText, setInstallmentText] = useState('2');
  const [date, setDate] = useState(todayInput());
  const [recurrence, setRecurrence] = useState<Recurrence>('Once');
  const [postingDay, setPostingDay] = useState(String(new Date().getDate()));
  const [postingDayTouched, setPostingDayTouched] = useState(false);
  const [status, setStatus] = useState<TransactionStatus>('Completed');
  const [notes, setNotes] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);
  const seenCategoryIds = useRef<Set<string> | null>(null);
  const seenCardIds = useRef<Set<string> | null>(null);
  const seenPartyIds = useRef<Set<string> | null>(null);

  const accounts = (data?.accounts ?? []).filter((account) => account.isActive);
  const checkingAccounts = accounts.filter((account) => account.type === 'Checking');
  const cards = (data?.cards ?? []).filter((card) => card.isActive);
  const parties = data?.parties ?? [];
  const categories = (data?.categories ?? []).filter(
    (category) => category.isActive && category.type === type,
  );
  const selectableAccounts = recurrence === 'Fixed' && type === 'Income' ? checkingAccounts : accounts;
  const selectedAccount = selectableAccounts.some((account) => account.id === accountId)
    ? accountId
    : selectableAccounts[0]?.id || '';
  const selectedCard = cards.some((card) => card.id === cardId) ? cardId : cards[0]?.id || '';
  const selectedCategory = categories.some((category) => category.id === categoryId)
    ? categoryId
    : categories[0]?.id || '';
  const expense = type === 'Expense';
  const fixed = recurrence === 'Fixed';
  const onCard = expense && funding === 'Card' && !fixed;
  const postingDayNumber = Number(postingDay);
  const forSomeone = onCard && payer === 'Other';
  const matchedParty = parties.find(
    (party) => party.name.localeCompare(personName.trim(), 'pt-BR', { sensitivity: 'accent' }) === 0,
  );
  const installmentCount = Number(installmentText);
  const parsedPreview = parseMoney(amount);
  const installmentPreview =
    onCard &&
    payment === 'Installment' &&
    parsedPreview !== null &&
    parsedPreview > 0 &&
    Number.isInteger(installmentCount) &&
    installmentCount >= 2 &&
    installmentCount <= 24
      ? splitInstallments(parsedPreview, installmentCount)
      : null;

  useEffect(() => {
    if (!data) return;
    const previous = seenCategoryIds.current;
    seenCategoryIds.current = new Set(data.categories.map((category) => category.id));
    if (previous) {
      const created = data.categories.find(
        (category) => !previous.has(category.id) && category.isActive && category.type === type,
      );
      if (created) setCategoryId(created.id);
    }

    const knownCards = seenCardIds.current;
    seenCardIds.current = new Set(data.cards.map((card) => card.id));
    if (knownCards) {
      const createdCard = data.cards.find((card) => !knownCards.has(card.id) && card.isActive);
      if (createdCard) {
        setCardId(createdCard.id);
        setFunding('Card');
        setType('Expense');
      }
    }

    const knownParties = seenPartyIds.current;
    seenPartyIds.current = new Set(data.parties.map((party) => party.id));
    if (knownParties) {
      const createdParty = data.parties.find((party) => !knownParties.has(party.id));
      if (createdParty) {
        setPayer('Other');
        setPersonName(createdParty.name);
        setFunding('Card');
        setType('Expense');
      }
    }
  }, [data, type]);

  async function submit() {
    const trimmed = description.trim();
    const parsedAmount = parseMoney(amount);
    if (!trimmed) {
      setError('Descrição é obrigatória.');
      return;
    }
    if (trimmed.length > 200) {
      setError('Descrição deve ter no máximo 200 caracteres.');
      return;
    }
    if (parsedAmount === null || parsedAmount <= 0) {
      setError('Valor deve ser maior que zero e ter até 2 casas decimais.');
      return;
    }
    if (onCard && !selectedCard) {
      setError('Cadastre um cartão antes de lançar a despesa.');
      return;
    }
    if (!onCard && !selectedAccount) {
      setError(
        fixed && !expense
          ? 'Cadastre uma conta corrente antes de lançar uma receita fixa.'
          : 'Cadastre uma conta antes de lançar uma movimentação.',
      );
      return;
    }
    if (fixed && (!Number.isInteger(postingDayNumber) || postingDayNumber < 1 || postingDayNumber > 31)) {
      setError('O dia de lançamento deve estar entre 1 e 31.');
      return;
    }
    if (onCard && payment === 'Installment' && !installmentPreview) {
      setError('Informe de 2 a 24 parcelas.');
      return;
    }
    const thirdPartyName = personName.trim();
    if (forSomeone && !thirdPartyName) {
      setError('Informe o nome da pessoa.');
      return;
    }
    if (forSomeone && thirdPartyName.length > 80) {
      setError('Nome deve ter no máximo 80 caracteres.');
      return;
    }
    if (!selectedCategory) {
      setError('Cadastre uma categoria do mesmo tipo antes de lançar uma movimentação.');
      return;
    }
    const isoDate = parseBrazilianDate(date);
    if (!isoDate) {
      setError('Use a data no formato DD/MM/AAAA.');
      return;
    }
    if (notes.trim().length > 1000) {
      setError('Observações devem ter no máximo 1000 caracteres.');
      return;
    }

    setSaving(true);
    setError(null);
    try {
      const thirdPartyId = forSomeone
        ? (matchedParty?.id ?? (await createThirdParty({ name: thirdPartyName })).id)
        : null;
      await createTransaction({
        accountId: onCard ? null : selectedAccount,
        creditCardId: onCard ? selectedCard : null,
        categoryId: selectedCategory,
        description: trimmed,
        amount: parsedAmount,
        type,
        date: toUtcNoon(isoDate),
        status,
        notes: notes.trim() ? notes.trim() : null,
        installments: onCard && payment === 'Installment' ? installmentCount : 1,
        thirdPartyId,
        isFixed: fixed,
        postingDay: fixed ? postingDayNumber : null,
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
      <View style={styles.header}>
        <Pressable
          accessibilityRole="button"
          onPress={() => router.back()}
          hitSlop={8}
          style={styles.back}
        >
          <Ionicons name="chevron-back" size={18} color={colors.primary} />
          <Text style={styles.backText}>Movimentos</Text>
        </Pressable>
        <Text style={styles.title}>Nova movimentação</Text>
        <Text style={styles.subtitle}>Valor, classificação e data do lançamento. A data já vem com o dia de hoje.</Text>
      </View>

      {loadError ? <Notice tone="error" message={loadError} /> : null}
      {error ? <Notice tone="error" message={error} /> : null}
      {loading ? <Notice message="Carregando contas e categorias..." /> : null}

      <View style={[styles.hero, expense ? styles.heroExpense : styles.heroIncome]}>
        <View style={styles.heroTop}>
          <Ionicons
            name={expense ? 'arrow-down-circle' : 'arrow-up-circle'}
            size={18}
            color="rgba(255,255,255,0.9)"
          />
          <Text style={styles.heroLabel}>{expense ? 'Despesa' : 'Receita'}</Text>
        </View>
        <View style={styles.amountRow}>
          <Text style={styles.currency}>R$</Text>
          <TextInput
            accessibilityLabel="Valor"
            value={amount}
            onChangeText={(text) => setAmount(maskMoney(text))}
            placeholder="0,00"
            placeholderTextColor="rgba(255,255,255,0.55)"
            keyboardType="number-pad"
            selectTextOnFocus
            style={styles.amountInput}
          />
        </View>
        <Text style={styles.heroHint}>
          {forSomeone
            ? 'Despesa de outra pessoa no seu cartão'
            : onCard
              ? payment === 'Installment'
                ? 'Valor total da compra no cartão'
                : 'Pagamento à vista no cartão'
              : expense
                ? 'Sai da conta escolhida'
                : 'Entra na conta escolhida'}
        </Text>
        <View style={styles.switch}>
          {entryTypes.map((option) => {
            const selected = option.value === type;
            return (
              <Pressable
                key={option.value}
                accessibilityRole="button"
                accessibilityState={{ selected }}
                onPress={() => {
                  setType(option.value);
                  setCategoryId('');
                  if (option.value === 'Income') setFunding('Account');
                }}
                style={[styles.switchOption, selected ? styles.switchOptionOn : null]}
              >
                <Text style={[styles.switchText, selected ? styles.switchTextOn : null]}>
                  {option.label}
                </Text>
              </Pressable>
            );
          })}
        </View>
      </View>

      <Panel title="Lançamento">
        <View style={[styles.pair, wide ? styles.pairWide : null]}>
          <View style={styles.pairItem}>
            <Field
              label="Descrição"
              value={description}
              onChangeText={setDescription}
              placeholder="Supermercado"
            />
          </View>
          <View style={styles.pairItem}>
            <Field
              label="Data"
              value={date}
              onChangeText={(text) => {
                setDate(text);
                if (!postingDayTouched) {
                  const day = text.trim().slice(0, 2);
                  if (/^\d{2}$/.test(day)) setPostingDay(String(Number(day)));
                }
              }}
              placeholder="DD/MM/AAAA"
            />
          </View>
        </View>
        <ChoiceGroup
          label="Repetição"
          value={recurrence}
          onChange={(value) => {
            setRecurrence(value);
            if (value === 'Fixed') {
              setFunding('Account');
              if (!postingDayTouched) {
                const day = date.trim().slice(0, 2);
                if (/^\d{2}$/.test(day)) setPostingDay(String(Number(day)));
              }
            }
          }}
          options={[
            { value: 'Once', label: 'Avulsa' },
            { value: 'Fixed', label: expense ? 'Despesa fixa' : 'Receita fixa' },
          ]}
        />
        {fixed ? (
          <>
            <Field
              label="Dia de lançamento"
              value={postingDay}
              onChangeText={(text) => {
                setPostingDayTouched(true);
                setPostingDay(text.replace(/\D/g, '').slice(0, 2));
              }}
              placeholder="5"
              keyboard="number-pad"
            />
            <Text style={styles.preview}>
              {expense
                ? 'Todo mês esta despesa entra sozinha na conta escolhida, no dia informado.'
                : 'Todo mês esta receita aparece e pede a conta corrente em que o valor entrou.'}
            </Text>
          </>
        ) : null}
      </Panel>

      <Panel title="Classificação">
        <ChoiceGroup
          label="Categoria"
          value={selectedCategory}
          onChange={setCategoryId}
          actionLabel="Cadastrar categoria"
          onAction={() => router.push({ pathname: '/new-category', params: { type } })}
          options={categories.map((category) => ({
            value: category.id,
            label: category.name,
            color: category.color,
          }))}
        />
        {!loading && categories.length === 0 ? (
          <Notice message="Não há categoria ativa deste tipo." />
        ) : null}
        {expense && !fixed ? (
          <ChoiceGroup
            label="Pagar com"
            value={funding}
            onChange={setFunding}
            options={[
              { value: 'Account', label: 'Conta' },
              { value: 'Card', label: 'Cartão' },
            ]}
          />
        ) : null}
        {onCard ? (
          <>
            {cards.length > 0 ? (
              <ChoiceGroup
                label="Cartão"
                value={selectedCard}
                onChange={setCardId}
                actionLabel="Cadastrar cartão"
                onAction={() => router.push('/new-card')}
                options={cards.map((card) => ({ value: card.id, label: card.name }))}
              />
            ) : !loading ? (
              <Notice message="Você ainda não tem um cartão ativo." />
            ) : null}
            {cards.length === 0 && !loading ? (
              <Button label="Cadastrar cartão" variant="secondary" onPress={() => router.push('/new-card')} />
            ) : null}
            <ChoiceGroup
              label="De quem é"
              value={payer}
              onChange={setPayer}
              options={[
                { value: 'Mine', label: 'Minha' },
                { value: 'Other', label: 'De outra pessoa' },
              ]}
            />
            {forSomeone ? (
              <>
                <Field
                  label="Nome da pessoa"
                  value={personName}
                  onChangeText={setPersonName}
                  placeholder="Mãe"
                />
                {parties.length > 0 ? (
                  <ChoiceGroup
                    label="Pessoas cadastradas"
                    value={matchedParty?.id ?? ''}
                    onChange={(id) => {
                      const party = parties.find((item) => item.id === id);
                      if (party) setPersonName(party.name);
                    }}
                    actionLabel="Gerenciar"
                    onAction={() => router.push('/third-parties')}
                    options={parties.map((party) => ({ value: party.id, label: party.name }))}
                  />
                ) : (
                  <Button
                    label="Cadastrar terceiros"
                    variant="secondary"
                    onPress={() => router.push('/third-parties')}
                  />
                )}
                <Text style={styles.preview}>
                  A compra fica como despesa de terceiros, separada das suas, para você cobrar depois.
                </Text>
              </>
            ) : null}
            <ChoiceGroup
              label="Pagamento"
              value={payment}
              onChange={setPayment}
              options={[
                { value: 'Sight', label: 'À vista' },
                { value: 'Installment', label: 'Parcelado' },
              ]}
            />
            {payment === 'Installment' ? (
              <>
                <Field
                  label="Parcelas"
                  value={installmentText}
                  onChangeText={(text) => setInstallmentText(text.replace(/\D/g, '').slice(0, 2))}
                  placeholder="2"
                  keyboard="number-pad"
                />
                {installmentPreview ? (
                  <Text style={styles.preview}>
                    {installmentPreview.every((part) => part === installmentPreview[0])
                      ? `${installmentCount}x de ${formatMoney(installmentPreview[0])}`
                      : `1ª parcela ${formatMoney(installmentPreview[0])} e as demais ${formatMoney(installmentPreview[1] ?? installmentPreview[0])}`}
                  </Text>
                ) : (
                  <Text style={styles.preview}>Use de 2 a 24 parcelas.</Text>
                )}
              </>
            ) : null}
          </>
        ) : selectableAccounts.length > 0 ? (
          <ChoiceGroup
            label={fixed && !expense ? 'Conta corrente' : 'Conta'}
            value={selectedAccount}
            onChange={setAccountId}
            options={selectableAccounts.map((account) => ({ value: account.id, label: account.name }))}
          />
        ) : !loading ? (
          <Notice
            message={
              fixed && !expense
                ? 'Você ainda não tem uma conta corrente ativa.'
                : 'Você ainda não tem uma conta ativa.'
            }
          />
        ) : null}
      </Panel>

      <Panel title="Situação">
        <ChoiceGroup label="Status" value={status} options={transactionStatuses} onChange={setStatus} />
        <Field
          label="Observações"
          value={notes}
          onChangeText={setNotes}
          placeholder="Opcional"
          multiline
        />
      </Panel>

      <Button
        label={
          saving
            ? 'Salvando...'
            : onCard && payment === 'Installment' && installmentPreview
              ? `Salvar ${installmentCount} parcelas`
              : forSomeone
                ? 'Salvar despesa de terceiro'
                : fixed && expense
                  ? 'Salvar despesa fixa'
                  : fixed
                    ? 'Salvar receita fixa'
                    : expense
                      ? 'Salvar despesa'
                      : 'Salvar receita'
        }
        onPress={() => void submit()}
        disabled={saving}
      />
      <Button label="Cancelar" variant="secondary" onPress={() => router.back()} />
    </Screen>
  );
}

function Panel({ title, children }: { title: string; children: ReactNode }) {
  return (
    <View style={styles.panel}>
      <Text style={styles.panelTitle}>{title}</Text>
      {children}
    </View>
  );
}

const styles = StyleSheet.create({
  header: {
    gap: 6,
  },
  back: {
    alignSelf: 'flex-start',
    flexDirection: 'row',
    alignItems: 'center',
    gap: 2,
    minHeight: 32,
  },
  backText: {
    color: colors.primary,
    fontSize: 15,
    fontWeight: '800',
  },
  title: {
    color: colors.ink,
    fontSize: 32,
    fontWeight: '800',
  },
  subtitle: {
    color: colors.muted,
    fontSize: 15,
    lineHeight: 21,
  },
  hero: {
    borderRadius: 24,
    padding: 18,
    gap: 14,
  },
  heroIncome: {
    backgroundColor: '#146B52',
  },
  heroExpense: {
    backgroundColor: '#8C3A32',
  },
  heroTop: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 8,
  },
  heroLabel: {
    color: 'rgba(255,255,255,0.9)',
    fontSize: 13,
    fontWeight: '800',
    letterSpacing: 0.6,
    textTransform: 'uppercase',
  },
  heroHint: {
    color: 'rgba(255,255,255,0.82)',
    fontSize: 13,
    lineHeight: 18,
  },
  amountRow: {
    flexDirection: 'row',
    alignItems: 'flex-end',
    gap: 8,
    width: '100%',
  },
  currency: {
    color: 'rgba(255,255,255,0.82)',
    fontSize: 22,
    fontWeight: '800',
    paddingBottom: 6,
  },
  amountInput: {
    flex: 1,
    minWidth: 0,
    color: '#FFFFFF',
    fontSize: 40,
    fontWeight: '800',
    minHeight: 52,
    paddingVertical: 0,
  },
  switch: {
    flexDirection: 'row',
    gap: 4,
    backgroundColor: 'rgba(255,255,255,0.16)',
    borderRadius: 16,
    padding: 4,
  },
  switchOption: {
    flex: 1,
    minHeight: 42,
    borderRadius: 12,
    alignItems: 'center',
    justifyContent: 'center',
  },
  switchOptionOn: {
    backgroundColor: '#FFFFFF',
  },
  switchText: {
    color: 'rgba(255,255,255,0.88)',
    fontSize: 15,
    fontWeight: '800',
  },
  switchTextOn: {
    color: colors.ink,
  },
  panel: {
    backgroundColor: colors.surface,
    borderRadius: 22,
    borderWidth: 1,
    borderColor: colors.line,
    padding: 16,
    gap: 14,
  },
  panelTitle: {
    color: colors.muted,
    fontSize: 12,
    fontWeight: '800',
    letterSpacing: 0.7,
    textTransform: 'uppercase',
  },
  pair: {
    gap: 14,
  },
  pairWide: {
    flexDirection: 'row',
    alignItems: 'flex-start',
  },
  pairItem: {
    flex: 1,
  },
  preview: {
    color: colors.muted,
    fontSize: 14,
    lineHeight: 20,
  },
});
