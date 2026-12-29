import { cleanup, render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { SignedInPage } from './SignedInPage';
import { ada, held, stubApi } from './testApi';

afterEach(() => {
  cleanup();
  vi.unstubAllGlobals();
});

describe('SignedInPage', () => {
  it.each([
    [7, '000007'],
    [123456, '123456'],
    [1234567, '1234567'],
  ])('shows customer %d as account number %s', (customerId, shown) => {
    render(<SignedInPage user={{ ...ada, customerId }} onSignedOut={vi.fn()} />);

    expect(screen.getByText(shown)).toBeTruthy();
  });

  it('can’t be signed out twice while signing out', async () => {
    const logout = held();
    const fetch = stubApi({ 'POST /api/auth/logout': [logout.response] });
    const onSignedOut = vi.fn();
    render(<SignedInPage user={ada} onSignedOut={onSignedOut} />);
    const user = userEvent.setup();
    const button = screen.getByRole('button', { name: 'Sign out' });

    await user.click(button);
    await user.click(button);

    expect(button).toHaveProperty('disabled', true);
    expect(fetch).toHaveBeenCalledTimes(1);
    logout.answer(new Response(null, { status: 204 }));
    await vi.waitFor(() => expect(onSignedOut).toHaveBeenCalledOnce());
  });

  it('clears the failure while trying to sign out again', async () => {
    const retry = held();
    stubApi({ 'POST /api/auth/logout': [new Error('offline'), retry.response] });
    render(<SignedInPage user={ada} onSignedOut={vi.fn()} />);
    const user = userEvent.setup();
    await user.click(screen.getByRole('button', { name: 'Sign out' }));
    expect(await screen.findByRole('alert')).toBeTruthy();

    await user.click(screen.getByRole('button', { name: 'Sign out' }));

    expect(screen.queryByRole('alert')).toBeNull();
  });
});
