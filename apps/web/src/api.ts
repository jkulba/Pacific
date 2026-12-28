export type CurrentUser = {
  userId: string;
  userName: string;
  customerId: number;
  customerName: string;
};

export type SignInResult = { user: CurrentUser } | { failure: 'refused' | 'limited' | 'error' };

// The API refuses any unsafe request that doesn't have this header.
const csrf = { 'X-CSRF': '1' };

/** The signed-in user, or null if there is no session. Throws if that can't be told. */
export async function getCurrentUser(): Promise<CurrentUser | null> {
  const response = await fetch('/api/auth/me');
  if (response.status === 401) return null;
  if (!response.ok) throw new Error(`Unexpected status ${response.status}`);
  return response.json();
}

export async function signIn(userName: string, password: string): Promise<SignInResult> {
  try {
    const response = await fetch('/api/auth/login', {
      method: 'POST',
      headers: { ...csrf, 'Content-Type': 'application/json' },
      body: JSON.stringify({ userName, password }),
    });
    if (response.ok) return { user: await response.json() };
    if (response.status === 401) return { failure: 'refused' };
    if (response.status === 429) return { failure: 'limited' };
    return { failure: 'error' };
  } catch {
    return { failure: 'error' };
  }
}

export async function signOut(): Promise<void> {
  const response = await fetch('/api/auth/logout', { method: 'POST', headers: csrf });
  if (!response.ok) throw new Error(`Unexpected status ${response.status}`);
}
