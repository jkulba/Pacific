# Spike: what the Static Web Apps proxy passes to App Service

For issue #11. The session design depends on the cookie getting through the proxy, so do this before any deployment. It uses the throwaway endpoint and page in [`tools/spikes/swa-proxy/`](../../tools/spikes/swa-proxy/), not the real app, and needs no database or secrets.

The Azure commands below follow Microsoft's documentation but **haven't been run**.

## Before you start

- An Azure subscription where you can create resources. **The Standard Static Web App and the B1 App Service plan are both paid**, so delete them when you're done (step 7).
- [Azure CLI](https://learn.microsoft.com/cli/azure/install-azure-cli), .NET 10 SDK, Node.js 24, `zip` and `curl`.

Run everything from the repo root, in one shell.

## 1. Set names

```sh
az login
rg=rg-swa-spike
location=westus2            # must be a region that offers Static Web Apps
api=swa-spike-api-$RANDOM   # must be unique across Azure
site=swa-spike-web
az group create --name $rg --location $location
```

## 2. Deploy the endpoint

```sh
az appservice plan create -g $rg -n swa-spike-plan --is-linux --sku B1
az webapp create -g $rg -n $api -p swa-spike-plan --runtime "DOTNETCORE:10.0"
az webapp update -g $rg -n $api --https-only true

out=$(mktemp -d)
dotnet publish tools/spikes/swa-proxy/api -c Release -o $out/publish
(cd $out/publish && zip -qr ../app.zip .)
az webapp deploy -g $rg -n $api --src-path $out/app.zip --type zip

apiHost=$(az webapp show -g $rg -n $api --query defaultHostName -o tsv)
curl -i https://$apiHost/api/spike/echo   # 200 before linking
```

## 3. Deploy the page and link the API

```sh
az staticwebapp create -g $rg -n $site --location $location --sku Standard
SWA_CLI_DEPLOYMENT_TOKEN=$(az staticwebapp secrets list -g $rg -n $site --query properties.apiKey -o tsv) \
  npx --yes @azure/static-web-apps-cli deploy tools/spikes/swa-proxy/site --env production

az staticwebapp backends link -g $rg -n $site --backend-region $location \
  --backend-resource-id $(az webapp show -g $rg -n $api --query id -o tsv)

siteHost=$(az staticwebapp show -g $rg -n $site --query defaultHostname -o tsv)
echo https://$siteHost
```

## 4. Check in a browser

Open the address and select **Run the checks**. Do this in Chrome or Edge, and also in Firefox and Safari if you can. Every line should say `PASS`. Copy the whole output.

Find your public IP address (search for "what is my IP"), and see which headers in the output contain it. `remoteIp` is likely to be a proxy.

## 5. Check whether the client IP can be faked

Per-client rate limits are only possible if the API can find a client IP that the caller can't choose.

```sh
curl -s https://$siteHost/api/spike/echo \
  -H 'X-Forwarded-For: 203.0.113.9' -H 'X-Azure-ClientIP: 203.0.113.9' -H 'CLIENT-IP: 203.0.113.9'
```

For each header, note whether `203.0.113.9` is still there, and where your real address appears relative to it. A header that keeps only the fake value must not be trusted.

## 6. Check that the API can't be reached around the proxy

```sh
curl -i https://$apiHost/api/spike/echo   # expect 401 or 403 now that it is linked
```

## 7. Delete everything

This removes every resource in the group and can't be undone. Check that the group holds only the spike's resources first.

```sh
az resource list -g $rg -o table
az group delete --name $rg
```

## 8. Record the result on #11

```text
Date and browsers:
Set-Cookie reaches the browser:          yes / no
Cookie reaches the API unchanged:        yes / no
X-CSRF arrives:                          yes / no
Sec-Fetch-Site arrives:                  yes / no, value:
Headers holding the real client IP:
Of those, which can the caller fake:
remoteIp:
API reachable around the proxy:          yes / no
Resources deleted:                       yes / no
```

## What the result means

- **The cookie doesn't survive:** stop, and reopen the session decision in #2 before any deployment.
- **`X-CSRF` doesn't arrive:** every sign-in would get 403. Reopen the CSRF design in #2.
- **`Sec-Fetch-Site` doesn't arrive:** the app doesn't use it today. Record it.
- **There is a client IP that can't be faked:** open an issue for per-client rate limits. Until then, one client can use up the shared sign-in limit for everyone.
