# web

The Acme sample app: sign in, see who you are and your customer, and sign out. Vite, React and TypeScript, calling the [service](../service/README.md) at `/api`.

## Prerequisites

- Node.js 24 or later

## Commands

Run these from `apps/web`.

```sh
npm ci         # install
npm test       # Vitest
npm run coverage  # Vitest with coverage, reported in coverage/
npm run build  # type-check, then build into dist/
npm run dev    # http://localhost:5173
```

CI runs `npm run coverage` and shows the table on the workflow run's page. No minimum coverage is enforced.

## Run it locally

1. Set up the API's [pepper key](../service/README.md#pepper-key) and [connection string](../service/README.md#create-a-user), and [create a user](../service/README.md#create-a-user).
2. In `apps/service`, run `./run.sh start`.
3. In `apps/web`, run `npm run dev` and open <http://localhost:5173>.

The dev server passes `/api` on to `http://localhost:5186`, so the page and the API share an origin, as they will on Azure.

The session cookie is `Secure`. Chromium accepts it over `http://localhost`, which is what was checked. Safari is known to be stricter; if signing in there returns you to the sign-in page, use Chrome, Edge or Firefox. Opening the dev server by another host name or an IP address over HTTP won't keep a session in any browser.

## Deployment

The build output is for Azure Static Web Apps (Standard plan), with the App Service linked at `/api`. `public/staticwebapp.config.json` is copied into it and sends unknown paths to `index.html`. Nothing is deployed yet: check the proxy first (#11).

The page to show is chosen in the browser, which is only for convenience. The API decides who may do what.
