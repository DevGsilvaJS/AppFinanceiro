import { Stack, useSegments, Redirect } from 'expo-router';
import { StatusBar } from 'expo-status-bar';
import { View } from 'react-native';
import { SafeAreaProvider } from 'react-native-safe-area-context';
import { AuthProvider, useAuth } from '../src/auth/AuthProvider';
import { colors } from '../src/theme';

export default function RootLayout() {
  return (
    <SafeAreaProvider>
      <AuthProvider>
        <StatusBar style="dark" />
        <AuthGate />
      </AuthProvider>
    </SafeAreaProvider>
  );
}

function AuthGate() {
  const { status } = useAuth();
  const segments = useSegments();
  const screen = segments[0];
  const onPublic = screen === 'login' || screen === 'register';

  if (status === 'loading') {
    return <View style={{ flex: 1, backgroundColor: colors.background }} />;
  }

  if (status === 'anonymous' && !onPublic) return <Redirect href="/login" />;
  if (status === 'authenticated' && onPublic) return <Redirect href="/" />;

  return (
    <Stack
      screenOptions={{
        headerShown: false,
        contentStyle: { backgroundColor: colors.background },
      }}
    />
  );
}
