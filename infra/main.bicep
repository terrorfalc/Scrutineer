// Scrutineer in Azure: one Linux web app on the free App Service tier, and a serverless Azure SQL database on the
// free offer. The app reaches the database as its own managed identity (Entra-only, no SQL passwords anywhere).
// Deployed into an existing resource group by .github/workflows/deploy.yml; see infra/README.md.

@description('Azure region for every resource.')
param location string = resourceGroup().location

@description('Region for the App Service plan and web app. UK West because this subscription has no free (F1) App Service quota in UK South, North Europe or West Europe.')
param appLocation string = 'ukwest'

@description('Short name used to build resource names.')
param name string = 'scrutineer'

@description('Lets new people register.')
param openRegistration bool = true

@description('Google sign-in OAuth client ID. Empty turns "Continue with Google" off.')
param googleClientId string = ''

@description('Google sign-in OAuth client secret.')
@secure()
param googleClientSecret string = ''

@description('App Service tier. F1 is free: it sleeps when idle and has a daily CPU allowance; B1 stays awake.')
@allowed([ 'F1', 'B1' ])
param appServiceSku string = 'F1'

// Globally unique names (web app and SQL server names are public DNS names).
var suffix = uniqueString(resourceGroup().id)
var webAppName = '${name}-${suffix}'
var sqlServerName = '${name}-sql-${suffix}'
var databaseName = name

resource identity 'Microsoft.ManagedIdentity/userAssignedIdentities@2023-01-31' = {
  name: '${name}-app'
  location: location
}

resource plan 'Microsoft.Web/serverfarms@2024-04-01' = {
  name: '${name}-plan'
  location: appLocation
  kind: 'linux'
  sku: {
    name: appServiceSku
  }
  properties: {
    reserved: true // Linux
  }
}

resource sqlServer 'Microsoft.Sql/servers@2023-08-01-preview' = {
  name: sqlServerName
  location: location
  properties: {
    minimalTlsVersion: '1.2'
    publicNetworkAccess: 'Enabled'
    administrators: {
      administratorType: 'ActiveDirectory'
      azureADOnlyAuthentication: true
      principalType: 'Application'
      login: identity.name
      sid: identity.properties.principalId
      tenantId: identity.properties.tenantId
    }
  }
}

// 0.0.0.0 is Azure's "allow Azure services" rule: the web app has no fixed outbound address on the free tier.
resource allowAzure 'Microsoft.Sql/servers/firewallRules@2023-08-01-preview' = {
  parent: sqlServer
  name: 'AllowAzureServices'
  properties: {
    startIpAddress: '0.0.0.0'
    endIpAddress: '0.0.0.0'
  }
}

// Serverless on the free offer (a few free databases per subscription): pauses when idle and when the monthly
// free allowance runs out, rather than billing.
resource database 'Microsoft.Sql/servers/databases@2023-08-01-preview' = {
  parent: sqlServer
  name: databaseName
  location: location
  sku: {
    name: 'GP_S_Gen5_2'
    tier: 'GeneralPurpose'
    family: 'Gen5'
    capacity: 2
  }
  properties: {
    useFreeLimit: true
    freeLimitExhaustionBehavior: 'AutoPause'
    autoPauseDelay: 60
    minCapacity: json('0.5')
    maxSizeBytes: 34359738368 // 32 GB, the free offer's limit
    zoneRedundant: false
    requestedBackupStorageRedundancy: 'Local'
  }
}

var connectionString = 'Server=tcp:${sqlServer.properties.fullyQualifiedDomainName},1433;Initial Catalog=${databaseName};Authentication=Active Directory Managed Identity;User Id=${identity.properties.clientId};Encrypt=True;Connect Timeout=60;'

resource webApp 'Microsoft.Web/sites@2024-04-01' = {
  name: webAppName
  location: appLocation
  kind: 'app,linux'
  identity: {
    type: 'UserAssigned'
    userAssignedIdentities: {
      '${identity.id}': {}
    }
  }
  properties: {
    serverFarmId: plan.id
    httpsOnly: true
    siteConfig: {
      linuxFxVersion: 'DOTNETCORE|10.0'
      appCommandLine: 'dotnet Scrutineer.Web.dll'
      alwaysOn: appServiceSku != 'F1' // not available on the free tier
      ftpsState: 'Disabled'
      minTlsVersion: '1.2'
      http20Enabled: true
      appSettings: [
        // Behind App Service's front end: take the visitor's address from X-Forwarded-For (last hop only),
        // so the sign-in rate limit is per visitor rather than one shared bucket.
        { name: 'ASPNETCORE_FORWARDEDHEADERS_ENABLED', value: 'true' }
        { name: 'Scrutineer__Database__MigrateOnStartup', value: 'true' }
        { name: 'Scrutineer__Registration__Open', value: string(openRegistration) }
        { name: 'Authentication__Google__ClientId', value: googleClientId }
        { name: 'Authentication__Google__ClientSecret', value: googleClientSecret }
      ]
      connectionStrings: [
        { name: 'Scrutineer', type: 'SQLAzure', connectionString: connectionString }
      ]
    }
  }
}

output webAppName string = webApp.name
output url string = 'https://${webApp.properties.defaultHostName}'
