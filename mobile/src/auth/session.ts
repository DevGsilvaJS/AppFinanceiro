import { Platform } from 'react-native';
import * as SecureStore from 'expo-secure-store';

const key = 'meufinanceiro.session';

export type SessionUser = {
  id: string;
  name: string;
  email: string;
};

export type Session = {
  accessToken: string;
  user: SessionUser;
};

export async function readSession(): Promise<Session | null> {
  const raw = Platform.OS === 'web' ? readWeb() : await SecureStore.getItemAsync(key);
  if (!raw) return null;
  try {
    const text = Platform.OS === 'web' ? raw : decodeStored(raw);
    const parsed = JSON.parse(text) as Session;
    if (!parsed.accessToken || !parsed.user?.id) return null;
    return parsed;
  } catch {
    return null;
  }
}

export async function saveSession(session: Session) {
  const text = JSON.stringify(session);
  if (Platform.OS === 'web') {
    writeWeb(text);
    return;
  }
  await SecureStore.setItemAsync(key, encodeStored(text));
}

export async function clearSession() {
  if (Platform.OS === 'web') {
    writeWeb(null);
    return;
  }
  await SecureStore.deleteItemAsync(key);
}

function readWeb() {
  if (typeof localStorage === 'undefined') return null;
  return localStorage.getItem(key);
}

function writeWeb(value: string | null) {
  if (typeof localStorage === 'undefined') return;
  if (value === null) localStorage.removeItem(key);
  else localStorage.setItem(key, value);
}

function encodeStored(value: string) {
  if (typeof globalThis.btoa === 'function') {
    const bytes = new TextEncoder().encode(value);
    let binary = '';
    bytes.forEach((byte) => {
      binary += String.fromCharCode(byte);
    });
    return `b64:${globalThis.btoa(binary)}`;
  }

  return value;
}

function decodeStored(value: string) {
  if (!value.startsWith('b64:') || typeof globalThis.atob !== 'function') return value;
  const binary = globalThis.atob(value.slice(4));
  const bytes = Uint8Array.from(binary, (char) => char.charCodeAt(0));
  return new TextDecoder().decode(bytes);
}