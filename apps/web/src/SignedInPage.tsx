import { useState } from 'react';
import { signOut, type CurrentUser } from './api';

export function SignedInPage({ user, onSignedOut }: { user: CurrentUser; onSignedOut: () => void }) {
  const [busy, setBusy] = useState(false);
  const [failed, setFailed] = useState(false);

  async function leave() {
    setBusy(true);
    setFailed(false);
    try {
      await signOut();
      onSignedOut();
    } catch {
      setFailed(true);
      setBusy(false);
    }
  }

  return (
    <section className="panel">
      <p className="eyebrow">Signed in as</p>
      <h1>{user.userName}</h1>
      <dl>
        <dt>Customer</dt>
        <dd>{user.customerName}</dd>
        <dt>Account no.</dt>
        <dd>{String(user.customerId).padStart(6, '0')}</dd>
      </dl>
      {failed && <p role="alert">Signing out failed. Try again.</p>}
      <button type="button" className="primary" disabled={busy} onClick={() => void leave()}>
        Sign out
      </button>
    </section>
  );
}
