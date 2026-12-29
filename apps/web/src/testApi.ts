import { vi } from 'vitest';

export const ada = { userId: '1', userName: 'ada', customerId: 7, customerName: 'Initech' };

// A status with no body, a user as JSON, a whole response, or a failure to reach the API.
export type Answer = number | typeof ada | Response | Error | Promise<Response>;

/** Answers each "METHOD path" from its list in turn. */
export function stubApi(answers: Record<string, Answer[]>) {
  const fetch = vi.fn(async (path: string, init?: RequestInit) => {
    const key = `${init?.method ?? 'GET'} ${path}`;
    const answer = answers[key]?.shift();
    if (answer === undefined) throw new Error(`Unexpected request: ${key}`);
    if (answer instanceof Error) throw answer;
    if (answer instanceof Response || answer instanceof Promise) return answer;
    return typeof answer === 'number'
      ? new Response(null, { status: answer })
      : Response.json(answer);
  });
  vi.stubGlobal('fetch', fetch);
  return fetch;
}

/** A response that doesn't arrive until it is given. */
export function held() {
  let answer!: (response: Response) => void;
  const response = new Promise<Response>((resolve) => (answer = resolve));
  return { response, answer };
}
