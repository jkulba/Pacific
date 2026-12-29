import { cleanup, render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { LoginPage } from './LoginPage';
import { ada, held, stubApi } from './testApi';

const passphrase = 'a long enough passphrase'; // betterleaks:allow (made up for these tests)

async function fillIn() {
  const user = userEvent.setup();
  await user.type(screen.getByLabelText('User name'), 'ada');
  await user.type(screen.getByLabelText('Password'), passphrase);
  return user;
}

afterEach(() => {
  cleanup();
  vi.unstubAllGlobals();
});

describe('LoginPage', () => {
  it('can’t be submitted again while signing in', async () => {
    const login = held();
    const fetch = stubApi({ 'POST /api/auth/login': [login.response] });
    const onSignedIn = vi.fn();
    render(<LoginPage onSignedIn={onSignedIn} />);
    const user = await fillIn();

    await user.click(screen.getByRole('button', { name: 'Sign in' }));
    const button = screen.getByRole('button', { name: 'Signing in…' });
    await user.click(button);

    expect(button).toHaveProperty('disabled', true);
    expect(fetch).toHaveBeenCalledTimes(1);
    login.answer(Response.json(ada));
    await vi.waitFor(() => expect(onSignedIn).toHaveBeenCalledWith(ada));
  });

  it('hides a shown password again on submit', async () => {
    stubApi({ 'POST /api/auth/login': [held().response] });
    render(<LoginPage onSignedIn={vi.fn()} />);
    const user = await fillIn();
    await user.click(screen.getByRole('button', { name: 'Show password' }));

    await user.click(screen.getByRole('button', { name: 'Sign in' }));

    expect(screen.getByLabelText('Password')).toHaveProperty('type', 'password');
  });

  it('clears the message while trying again, and then signs in', async () => {
    const retry = held();
    stubApi({ 'POST /api/auth/login': [401, retry.response] });
    const onSignedIn = vi.fn();
    render(<LoginPage onSignedIn={onSignedIn} />);
    const user = await fillIn();
    await user.click(screen.getByRole('button', { name: 'Sign in' }));
    expect(await screen.findByRole('alert')).toBeTruthy();

    await user.click(screen.getByRole('button', { name: 'Sign in' }));

    expect(screen.queryByRole('alert')).toBeNull();
    retry.answer(Response.json(ada));
    await vi.waitFor(() => expect(onSignedIn).toHaveBeenCalledWith(ada));
  });
});
