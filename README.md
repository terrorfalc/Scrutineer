# Scrutineer

Scrutineer keeps a track car's maintenance honest: log track days and sprints, and it tells you what is due before the next outing.

Local development uses SQL Server LocalDB. Production runs in Azure (free App Service tier plus a free serverless Azure SQL database), described in `infra/main.bicep` and deployed by GitHub Actions on every push to main; see `infra/README.md`.

Create or update the local database:

```
dotnet ef database update --project src/Scrutineer.Web
```

Run the app:

```
dotnet run --project src/Scrutineer.Web
```

Run the tests:

```
dotnet test Scrutineer.slnx
```

## Registration

`Scrutineer:Registration:Open` switches registration on. The app's own default is closed, but it is open in `appsettings.Development.json` and in Azure (`openRegistration` in `infra/main.bicep`). Set that to `false` and push to close it.

## Google sign-in

"Continue with Google" appears when `Authentication:Google:ClientId` and `ClientSecret` are both set. How to get them, and where they live locally and in Azure, is in `infra/README.md`.

## Where things are

The design spec and implementation plans are in `docs/superpowers/`.
