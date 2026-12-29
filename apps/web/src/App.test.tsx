import { cleanup, render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { App } from './App';
import { ada, held, stubApi } from './testApi';

const passphrase = 'a long enough passphrase'; // betterleaks:allow (made up for these tests)

async function signIn() {
  const user = userEvent.setup();
  await user.type(await screen.findByLabelText('User name'), 'ada');
  await user.type(screen.getByLabelText('Password'), passphrase);
  await user.click(screen.getByRole('button', { name: 'Sign in' }));
  return user;
}

afterEach(() => {
  cleanup();
  vi.unstubAllGlobals();
});

describe('App', () => {
  it('signs in and shows who the user is and their customer', async () => {
    const fetch = stubApi({ 'GET /api/auth/me': [401], 'POST /api/auth/login': [ada] });
    render(<App />);

    await signIn();

    expect(await screen.findByRole('heading', { name: 'ada' })).toBeTruthy();
    expect(screen.getByText('Initech')).toBeTruthy();
    const [, init] = fetch.mock.calls[1];
    expect(new Headers(init?.headers).get('X-CSRF')).toBe('1');
    expect(JSON.parse(String(init?.body))).toEqual({ userName: 'ada', password: passphrase });
  });

  it('keeps the user signed in after a reload', async () => {
    stubApi({ 'GET /api/auth/me': [ada] });

    render(<App />);

    expect(await screen.findByRole('heading', { name: 'ada' })).toBeTruthy();
    expect(screen.queryByLabelText('Password')).toBeNull();
  });

  it.each([
    [401, 'That user name and password didn’t work.'],
    [429, 'Too many sign-in attempts. Wait a minute, then try again.'],
    [500, 'Something went wrong. Try again.'],
    [new Error('offline'), 'Something went wrong. Try again.'],
  ])('explains a sign-in answered with %s', async (answer, message) => {
    stubApi({ 'GET /api/auth/me': [401], 'POST /api/auth/login': [answer] });
    render(<App />);

    await signIn();

    expect((await screen.findByRole('alert')).textContent).toBe(message);
    expect(screen.getByRole('button', { name: 'Sign in' })).toHaveProperty('disabled', false);
  });

  it('can show and hide the password, and lets browsers fill both fields', async () => {
    stubApi({ 'GET /api/auth/me': [401] });
    render(<App />);
    const password = await screen.findByLabelText('Password');
    const user = userEvent.setup();

    expect(password).toHaveProperty('type', 'password');
    await user.click(screen.getByRole('button', { name: 'Show password' }));
    expect(password).toHaveProperty('type', 'text');
    await user.click(screen.getByRole('button', { name: 'Hide password' }));
    expect(password).toHaveProperty('type', 'password');

    expect(password.getAttribute('autocomplete')).toBe('current-password');
    expect(screen.getByLabelText('User name').getAttribute('autocomplete')).toBe('username');
    expect(password.hasAttribute('maxlength')).toBe(false);
  });

  it('signs out', async () => {
    const fetch = stubApi({ 'GET /api/auth/me': [ada], 'POST /api/auth/logout': [204] });
    render(<App />);

    await userEvent.click(await screen.findByRole('button', { name: 'Sign out' }));

    expect(await screen.findByLabelText('User name')).toBeTruthy();
    const [, init] = fetch.mock.calls[1];
    expect(new Headers(init?.headers).get('X-CSRF')).toBe('1');
  });

  it('stays on the signed-in page if signing out fails', async () => {
    stubApi({ 'GET /api/auth/me': [ada], 'POST /api/auth/logout': [500] });
    render(<App />);

    await userEvent.click(await screen.findByRole('button', { name: 'Sign out' }));

    expect((await screen.findByRole('alert')).textContent).toBe('Signing out failed. Try again.');
    expect(screen.getByRole('heading', { name: 'ada' })).toBeTruthy();
  });

  it('offers to try again if it can’t tell whether there is a session', async () => {
    stubApi({ 'GET /api/auth/me': [502, ada] });
    render(<App />);

    await userEvent.click(await screen.findByRole('button', { name: 'Try again' }));

    expect(await screen.findByRole('heading', { name: 'ada' })).toBeTruthy();
  });

  it('says it is checking while it waits to hear whether there is a session', async () => {
    const me = held();
    stubApi({ 'GET /api/auth/me': [me.response] });

    render(<App />);

    expect(screen.getByRole('status').textContent).toBe('Checking your session…');
    me.answer(new Response(null, { status: 401 }));
    expect(await screen.findByLabelText('User name')).toBeTruthy();
    expect(screen.queryByRole('status')).toBeNull();
  });

  it('keeps offering to try again while the API can’t be reached', async () => {
    const fetch = stubApi({ 'GET /api/auth/me': [new Error('offline'), 502] });
    render(<App />);

    await userEvent.click(await screen.findByRole('button', { name: 'Try again' }));

    expect(await screen.findByRole('button', { name: 'Try again' })).toBeTruthy();
    expect(screen.queryByLabelText('User name')).toBeNull();
    expect(fetch).toHaveBeenCalledTimes(2);
  });
});
