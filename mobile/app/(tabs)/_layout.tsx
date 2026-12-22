import { Ionicons } from '@expo/vector-icons';
import { Tabs } from 'expo-router';
import { Text } from 'react-native';
import { colors } from '../../src/theme';

const tabIconColor = (focused: boolean) => (focused ? colors.tabActive : colors.muted);

export default function TabsLayout() {
  return (
    <Tabs
      screenOptions={{
        headerShown: false,
        tabBarActiveTintColor: colors.tabActive,
        tabBarInactiveTintColor: colors.muted,
        tabBarLabel: ({ focused, children }) => (
          <Text
            style={{
              fontSize: 11,
              fontWeight: '700',
              color: focused ? colors.ink : colors.muted,
            }}
          >
            {children}
          </Text>
        ),
        tabBarStyle: {
          backgroundColor: colors.surface,
          borderTopColor: colors.line,
        },
      }}
    >
      <Tabs.Screen
        name="index"
        options={{
          title: 'Início',
          tabBarIcon: ({ size, focused }) => (
            <Ionicons name={focused ? 'home' : 'home-outline'} color={tabIconColor(focused)} size={size} />
          ),
        }}
      />
      <Tabs.Screen
        name="accounts"
        options={{
          title: 'Contas',
          tabBarIcon: ({ size, focused }) => (
            <Ionicons
              name={focused ? 'wallet' : 'wallet-outline'}
              color={tabIconColor(focused)}
              size={size}
            />
          ),
        }}
      />
      <Tabs.Screen
        name="cards"
        options={{
          title: 'Cartões',
          tabBarIcon: ({ size, focused }) => (
            <Ionicons name={focused ? 'card' : 'card-outline'} color={tabIconColor(focused)} size={size} />
          ),
        }}
      />
      <Tabs.Screen
        name="fixos"
        options={{
          title: 'Fixos',
          tabBarIcon: ({ size, focused }) => (
            <Ionicons
              name={focused ? 'repeat' : 'repeat-outline'}
              color={tabIconColor(focused)}
              size={size}
            />
          ),
        }}
      />
      <Tabs.Screen
        name="transactions"
        options={{
          title: 'Movimentos',
          tabBarIcon: ({ size, focused }) => (
            <Ionicons
              name={focused ? 'swap-horizontal' : 'swap-horizontal-outline'}
              color={tabIconColor(focused)}
              size={size}
            />
          ),
        }}
      />
    </Tabs>
  );
}