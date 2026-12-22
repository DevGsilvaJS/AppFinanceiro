import { ReactNode } from 'react';
import { Ionicons } from '@expo/vector-icons';
import {
  KeyboardAvoidingView,
  Platform,
  ScrollView,
  StyleSheet,
  Text,
  useWindowDimensions,
  View,
} from 'react-native';
import { useSafeAreaInsets } from 'react-native-safe-area-context';
import { colors } from '../theme';

type Props = {
  title: string;
  subtitle: string;
  children: ReactNode;
};

export function AuthFrame({ title, subtitle, children }: Props) {
  const insets = useSafeAreaInsets();
  const { width } = useWindowDimensions();
  const wide = width >= 860;

  return (
    <View style={styles.page}>
      <KeyboardAvoidingView
        style={styles.avoid}
        behavior={Platform.OS === 'ios' ? 'padding' : undefined}
      >
        <View style={[styles.panel, wide ? styles.panelWide : styles.panelFull]}>
          <View style={[styles.hero, { paddingTop: wide ? 36 : insets.top + 28 }]}>
            <View style={styles.orbLarge} />
            <View style={styles.orbSmall} />
            <View style={styles.mark}>
              <Ionicons name="leaf" size={22} color="#E8F8F1" />
            </View>
            <Text style={styles.brand}>MeuFinanceiro</Text>
            <Text style={styles.title}>{title}</Text>
            <Text style={styles.subtitle}>{subtitle}</Text>
          </View>
          <ScrollView
            style={styles.sheet}
            contentContainerStyle={[styles.sheetContent, { paddingBottom: insets.bottom + 28 }]}
            keyboardShouldPersistTaps="handled"
            showsVerticalScrollIndicator={false}
          >
            {children}
          </ScrollView>
        </View>
      </KeyboardAvoidingView>
    </View>
  );
}

const styles = StyleSheet.create({
  page: {
    flex: 1,
    backgroundColor: '#0B2E24',
    alignItems: 'center',
    justifyContent: 'center',
  },
  avoid: {
    flex: 1,
    width: '100%',
    alignItems: 'center',
    justifyContent: 'center',
  },
  panel: {
    width: '100%',
    backgroundColor: '#123F33',
    overflow: 'hidden',
  },
  panelFull: {
    flex: 1,
  },
  panelWide: {
    maxWidth: 460,
    height: 760,
    maxHeight: '92%',
    borderRadius: 32,
    shadowColor: '#04140F',
    shadowOpacity: 0.28,
    shadowRadius: 28,
    shadowOffset: { width: 0, height: 16 },
    elevation: 12,
  },
  hero: {
    paddingHorizontal: 28,
    paddingBottom: 54,
    gap: 8,
  },
  orbLarge: {
    position: 'absolute',
    width: 180,
    height: 180,
    borderRadius: 90,
    backgroundColor: 'rgba(255,255,255,0.06)',
    top: -48,
    right: -36,
  },
  orbSmall: {
    position: 'absolute',
    width: 90,
    height: 90,
    borderRadius: 45,
    backgroundColor: 'rgba(167,224,196,0.16)',
    bottom: 18,
    left: -28,
  },
  mark: {
    width: 48,
    height: 48,
    borderRadius: 16,
    alignItems: 'center',
    justifyContent: 'center',
    backgroundColor: 'rgba(255,255,255,0.12)',
    borderWidth: 1,
    borderColor: 'rgba(255,255,255,0.18)',
    marginBottom: 8,
  },
  brand: {
    color: '#B7E4D2',
    fontSize: 13,
    fontWeight: '800',
    letterSpacing: 1.2,
    textTransform: 'uppercase',
  },
  title: {
    color: '#F7FBF9',
    fontSize: 34,
    lineHeight: 40,
    fontWeight: '800',
  },
  subtitle: {
    color: 'rgba(247,251,249,0.78)',
    fontSize: 16,
    lineHeight: 23,
    maxWidth: 320,
  },
  sheet: {
    flex: 1,
    marginTop: -28,
    backgroundColor: colors.surface,
    borderTopLeftRadius: 28,
    borderTopRightRadius: 28,
  },
  sheetContent: {
    paddingHorizontal: 24,
    paddingTop: 28,
    gap: 16,
  },
});
