# Azure setup

Everything Scrutineer runs on in Azure is in `main.bicep`; `.github/workflows/deploy.yml` applies it on every
push to main, then deploys the app.

| Resource | What it is | Cost |
|---|---|---|
| `scrutineer-plan` | Linux App Service plan, F1, in UK West (no free quota in UK South) | Free (sleeps when idle; 60 CPU minutes a day) |
| `scrutineer-<suffix>` | The web app, `https://scrutineer-<suffix>.azurewebsites.net` | Included in the plan |
| `scrutineer-app` | Managed identity the app signs in to SQL as | Free |
| `scrutineer-sql-<suffix>` / `scrutineer` | Azure SQL server and serverless database on the free offer | Free (the free offer allows a few databases per subscription) |

## First-time setup (once)

1. `az login`, then run `infra/bootstrap.ps1`. It creates the `rg-scrutineer` resource group and the
   `scrutineer-github-deploy` identity GitHub signs in as (Contributor on that resource group only), and prints
   three IDs.
2. Put the three IDs in the `env` block of `.github/workflows/deploy.yml` (they are not secrets) and push to main.
3. Register on the site. Registration is open in Azure (`openRegistration` in `main.bicep`); set it to
   `false` and push to close it.

## Google sign-in

"Continue with Google" appears only when both Google settings are present.

1. In the [Google Cloud console](https://console.cloud.google.com/), create a project, set up the OAuth
   consent screen (External, app name Scrutineer), then add an OAuth client ID of type "Web application" with these
   authorised redirect URIs:
   - `https://scrutineer-dutmn6gttknnu.azurewebsites.net/signin-google`
   - `https://localhost:7154/signin-google` (for local development)
2. Give the client to GitHub: repository variable `GOOGLE_CLIENT_ID` and repository secret `GOOGLE_CLIENT_SECRET`
   (Settings → Secrets and variables → Actions, or `gh variable set` / `gh secret set`).
3. Run Deploy (or push to main). The deploy passes both to `main.bicep`, which puts them in the app's settings.

Locally, keep them in user secrets rather than in a file in the repo:

```
dotnet user-secrets set "Authentication:Google:ClientId" "<id>" --project src/Scrutineer.Web
dotnet user-secrets set "Authentication:Google:ClientSecret" "<secret>" --project src/Scrutineer.Web
```

## Notes

- GitHub identifies this repo to Azure by its IDs (`repo:terrorfalc@26527862/Scrutineer@1485705356:ref:refs/heads/main`),
  not its name; the deploy identity's federated credential must match that exactly.

- The first page after a quiet spell is slow: the free app and the paused database both wake up (up to a minute).
- To look at the data yourself, make yourself the SQL server's Entra admin in the portal (the app's identity is
  the admin by default), or move to a group containing both.
- To go to the paid tier, deploy with `appServiceSku=B1` (about £10 a month; stays awake).
