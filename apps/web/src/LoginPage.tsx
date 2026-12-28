import { useState, type FormEvent } from 'react';
import { signIn, type CurrentUser } from './api';

const messages = {
  refused: 'That user name and password didn’t work.',
  limited: 'Too many sign-in attempts. Wait a minute, then try again.',
  error: 'Something went wrong. Try again.',
};

export function LoginPage({ onSignedIn }: { onSignedIn: (user: CurrentUser) => void }) {
  const [shown, setShown] = useState(false);
  const [busy, setBusy] = useState(false);
  const [message, setMessage] = useState('');

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    // Read from the form, so that whatever a password manager filled in is what gets sent.
    const form = new FormData(event.currentTarget);
    // Hidden again, so that the browser still sees a password field when it offers to save it.
    setShown(false);
    setBusy(true);
    setMessage('');
    const result = await signIn(String(form.get('userName')), String(form.get('password')));
    if ('user' in result) {
      onSignedIn(result.user);
    } else {
      setMessage(messages[result.failure]);
      setBusy(false);
    }
  }

  return (
    <form className="panel" onSubmit={submit}>
      <h1>Sign in</h1>
      <label htmlFor="userName">User name</label>
      <input
        id="userName"
        name="userName"
        autoComplete="username"
        autoCapitalize="none"
        spellCheck={false}
        required
      />
      <label htmlFor="password">Password</label>
      <div className="password">
        <input
          id="password"
          name="password"
          type={shown ? 'text' : 'password'}
          autoComplete="current-password"
          autoCapitalize="none"
          spellCheck={false}
          required
        />
        <button
          type="button"
          aria-controls="password"
          aria-label={shown ? 'Hide password' : 'Show password'} // betterleaks:allow (a button label)
          onClick={() => setShown(!shown)}
        >
          {shown ? 'Hide' : 'Show'}
        </button>
      </div>
      {message && <p role="alert">{message}</p>}
      <button type="submit" className="primary" disabled={busy}>
        {busy ? 'Signing in…' : 'Sign in'}
      </button>
    </form>
  );
}
