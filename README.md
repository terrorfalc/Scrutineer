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

Registration is closed by default. To create the owner's account, set `Scrutineer:Registration:Open` to `true` (it already is in `appsettings.Development.json`), register, then set it back to `false`. In Azure, run the Deploy workflow by hand with "Open registration" ticked, register, then deploy again.

## Where things are

The design spec and implementation plans are in `docs/superpowers/`.
