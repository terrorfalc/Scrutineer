# One-off setup, run once by the owner (or Claude on the owner's behalf) after `az login`.
# Creates the resource group and a deploy identity that GitHub Actions signs in as with a short-lived
# OIDC token (no Azure secret is stored in GitHub). Safe to re-run: existing pieces are reused.
param(
    [string]$ResourceGroup = 'rg-scrutineer',
    [string]$Location = 'uksouth',
    [string]$AppName = 'scrutineer-github-deploy',
    # The token subject GitHub presents for pushes to main. Newer repos use immutable IDs
    # (repo:owner@<ownerId>/name@<repoId>:ref:refs/heads/main); the failed sign-in error shows the exact value.
    [string]$Subject = 'repo:terrorfalc@26527862/Scrutineer@1485705356:ref:refs/heads/main'
)
$ErrorActionPreference = 'Stop'

foreach ($provider in 'Microsoft.Web', 'Microsoft.Sql', 'Microsoft.ManagedIdentity') {
    az provider register --namespace $provider --output none
}

az group create --name $ResourceGroup --location $Location --output none
$subscriptionId = az account show --query id -o tsv
$tenantId = az account show --query tenantId -o tsv

$appId = az ad app list --display-name $AppName --query '[0].appId' -o tsv
if (-not $appId) { $appId = az ad app create --display-name $AppName --query appId -o tsv }
if (-not (az ad sp list --filter "appId eq '$appId'" --query '[0].id' -o tsv)) { az ad sp create --id $appId --output none }

$subject = $Subject
$existing = az ad app federated-credential list --id $appId --query "[?subject=='$subject'].name" -o tsv
if (-not $existing) {
    $credential = @{ name = 'github-main-ids'; issuer = 'https://token.actions.githubusercontent.com'; subject = $subject; audiences = @('api://AzureADTokenExchange') } | ConvertTo-Json -Compress
    $file = New-TemporaryFile
    Set-Content -Path $file -Value $credential
    az ad app federated-credential create --id $appId --parameters "@$file" --output none
    Remove-Item $file
}

az role assignment create --assignee $appId --role Contributor --scope "/subscriptions/$subscriptionId/resourceGroups/$ResourceGroup" --output none

Write-Output "AZURE_CLIENT_ID=$appId"
Write-Output "AZURE_TENANT_ID=$tenantId"
Write-Output "AZURE_SUBSCRIPTION_ID=$subscriptionId"
