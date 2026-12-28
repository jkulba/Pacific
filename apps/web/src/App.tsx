import { useCallback, useEffect, useState } from 'react';
import { getCurrentUser, type CurrentUser } from './api';
import { LoginPage } from './LoginPage';
import { Logo } from './Logo';
import { SignedInPage } from './SignedInPage';

type Session =
  | { status: 'checking' }
  | { status: 'unknown' }
  | { status: 'signedOut' }
  | { status: 'signedIn'; user: CurrentUser };

// Which page to show is only for convenience. The API decides what a user may do.
export function App() {
  const [session, setSession] = useState<Session>({ status: 'checking' });

  const check = useCallback(async () => {
    setSession({ status: 'checking' });
    try {
      const user = await getCurrentUser();
      setSession(user ? { status: 'signedIn', user } : { status: 'signedOut' });
    } catch {
      setSession({ status: 'unknown' });
    }
  }, []);

  useEffect(() => {
    void check();
  }, [check]);

  return (
    <main className="ticket">
      <header className="masthead">
        <Logo />
        <p>Supply &amp; freight · Customer desk</p>
      </header>
      {session.status === 'checking' && <p role="status">Checking your session…</p>}
      {session.status === 'unknown' && (
        <section className="panel">
          <p role="alert">We can’t reach Acme right now.</p>
          <button type="button" className="primary" onClick={() => void check()}>
            Try again
          </button>
        </section>
      )}
      {session.status === 'signedOut' && (
        <LoginPage onSignedIn={(user) => setSession({ status: 'signedIn', user })} />
      )}
      {session.status === 'signedIn' && (
        <SignedInPage user={session.user} onSignedOut={() => setSession({ status: 'signedOut' })} />
      )}
    </main>
  );
}
