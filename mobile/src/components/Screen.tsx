import { ReactNode } from 'react';
import { RefreshControl, ScrollView, StyleSheet, View } from 'react-native';
import { useSafeAreaInsets } from 'react-native-safe-area-context';
import { colors, space } from '../theme';

type Props = {
  children: ReactNode;
  refreshing?: boolean;
  onRefresh?: () => void;
  overlay?: ReactNode;
};

export function Screen({ children, refreshing = false, onRefresh, overlay }: Props) {
  const insets = useSafeAreaInsets();

  return (
    <View style={styles.frame}>
      <ScrollView
        style={styles.scroll}
        keyboardShouldPersistTaps="handled"
        contentContainerStyle={[
          styles.content,
          { paddingTop: insets.top + 20, paddingBottom: insets.bottom + 28 },
        ]}
        refreshControl={
          onRefresh ? (
            <RefreshControl refreshing={refreshing} onRefresh={onRefresh} tintColor={colors.primary} />
          ) : undefined
        }
      >
        {children}
      </ScrollView>
      {overlay ? (
        <View style={styles.overlay} pointerEvents="box-none">
          <View
            style={[
              styles.overlayRail,
              { paddingTop: insets.top + 12, paddingRight: space.screen },
            ]}
            pointerEvents="box-none"
          >
            {overlay}
          </View>
        </View>
      ) : null}
    </View>
  );
}

const styles = StyleSheet.create({
  frame: {
    flex: 1,
    alignItems: 'center',
    backgroundColor: colors.background,
  },
  scroll: {
    flex: 1,
    width: '100%',
    maxWidth: 760,
  },
  content: {
    paddingHorizontal: space.screen,
    gap: 16,
  },
  overlay: {
    ...StyleSheet.absoluteFill,
    alignItems: 'center',
  },
  overlayRail: {
    width: '100%',
    maxWidth: 760,
    flex: 1,
    alignItems: 'flex-end',
  },
});
