# Azure setup

Everything Scrutineer runs on in Azure is in `main.bicep`; `.github/workflows/deploy.yml` applies it on every
push to main, then deploys the app.

| Resource | What it is | Cost |
|---|---|---|
| `scrutineer-plan` | Windows App Service plan, F1 (the subscription has no free Linux quota in UK South) | Free (sleeps when idle; 60 CPU minutes a day) |
| `scrutineer-<suffix>` | The web app, `https://scrutineer-<suffix>.azurewebsites.net` | Included in the plan |
| `scrutineer-app` | Managed identity the app signs in to SQL as | Free |
| `scrutineer-sql-<suffix>` / `scrutineer` | Azure SQL server and serverless database on the free offer | Free (the free offer allows a few databases per subscription) |

## First-time setup (once)

1. `az login`, then run `infra/bootstrap.ps1`. It creates the `rg-scrutineer` resource group and the
   `scrutineer-github-deploy` identity GitHub signs in as (Contributor on that resource group only), and prints
   three IDs.
2. Put the three IDs in the `env` block of `.github/workflows/deploy.yml` (they are not secrets) and push to main.
3. Create the owner's account: on GitHub, Actions → Deploy → Run workflow with "Open registration" ticked;
   register on the site; then run Deploy again without it (any later push to main also closes it).

## Notes

- GitHub identifies this repo to Azure by its IDs (`repo:terrorfalc@26527862/Scrutineer@1485705356:ref:refs/heads/main`),
  not its name; the deploy identity's federated credential must match that exactly.

- The first page after a quiet spell is slow: the free app and the paused database both wake up (up to a minute).
- To look at the data yourself, make yourself the SQL server's Entra admin in the portal (the app's identity is
  the admin by default), or move to a group containing both.
- To go to the paid tier, deploy with `appServiceSku=B1` (about £10 a month; stays awake).
