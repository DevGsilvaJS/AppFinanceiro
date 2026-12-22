import { request } from './client';
import type { Session } from '../auth/session';

type AuthResponse = Session;

export function register(input: {
  fullName: string;
  email: string;
  password: string;
  passwordConfirmation: string;
}) {
  return request<AuthResponse>('/api/auth/register', {
    method: 'POST',
    body: JSON.stringify(input),
  });
}

export function login(input: { email: string; password: string }) {
  return request<AuthResponse>('/api/auth/login', {
    method: 'POST',
    body: JSON.stringify(input),
  });
}
