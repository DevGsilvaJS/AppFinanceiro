import { createContext, ReactNode, useCallback, useContext, useEffect, useMemo, useState } from 'react';
import { login as loginRequest, register as registerRequest } from '../api/auth';
import { setAccessToken, setUnauthorizedHandler } from '../api/client';
import { clearSession, readSession, saveSession, type Session, type SessionUser } from './session';

type Status = 'loading' | 'anonymous' | 'authenticated';

type AuthContextValue = {
  status: Status;
  user: SessionUser | null;
  signIn: (email: string, password: string) => Promise<void>;
  signUp: (input: {
    fullName: string;
    email: string;
    password: string;
    passwordConfirmation: string;
  }) => Promise<void>;
  signOut: () => Promise<void>;
};

const AuthContext = createContext<AuthContextValue | null>(null);

export function AuthProvider({ children }: { children: ReactNode }) {
  const [status, setStatus] = useState<Status>('loading');
  const [user, setUser] = useState<SessionUser | null>(null);

  const apply = useCallback(async (session: Session | null) => {
    if (!session) {
      await clearSession();
      setAccessToken(null);
      setUser(null);
      setStatus('anonymous');
      return;
    }

    await saveSession(session);
    setAccessToken(session.accessToken);
    setUser(session.user);
    setStatus('authenticated');
  }, []);

  useEffect(() => {
    setUnauthorizedHandler(() => {
      void apply(null);
    });
    void readSession().then((session) => {
      if (!session) {
        setAccessToken(null);
        setStatus('anonymous');
        return;
      }
      setAccessToken(session.accessToken);
      setUser(session.user);
      setStatus('authenticated');
    });
  }, [apply]);

  const value = useMemo<AuthContextValue>(
    () => ({
      status,
      user,
      signIn: async (email, password) => {
        await apply(await loginRequest({ email, password }));
      },
      signUp: async (input) => {
        await apply(await registerRequest(input));
      },
      signOut: () => apply(null),
    }),
    [apply, status, user],
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth() {
  const value = useContext(AuthContext);
  if (!value) throw new Error('useAuth deve ficar dentro de AuthProvider.');
  return value;
}
