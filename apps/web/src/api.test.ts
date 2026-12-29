import { afterEach, describe, expect, it, vi } from 'vitest';
import { getCurrentUser, signIn, signOut } from './api';
import { stubApi } from './testApi';

afterEach(() => {
  vi.unstubAllGlobals();
});

describe('api', () => {
  it('can’t tell whether there is a session if the API can’t be reached', async () => {
    stubApi({ 'GET /api/auth/me': [new Error('offline')] });

    await expect(getCurrentUser()).rejects.toThrow('offline');
  });

  it('reports a sign-in answered with a body that isn’t JSON as an error', async () => {
    stubApi({ 'POST /api/auth/login': [new Response('<html>')] });

    expect(await signIn('ada', 'anything')).toEqual({ failure: 'error' });
  });

  it('fails to sign out if the API can’t be reached', async () => {
    stubApi({ 'POST /api/auth/logout': [new Error('offline')] });

    await expect(signOut()).rejects.toThrow('offline');
  });
});
