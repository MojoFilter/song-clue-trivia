param(
    [Parameter(Mandatory = $true)]
    [string] $ConnectionString,

    [Parameter(Mandatory = $true)]
    [string] $HostPasscode,

    [string] $ResourceGroup = "songclue-rg",
    [string] $Location = "eastus",
    [string] $EnvironmentName = "songclue-env",
    [string] $AppName = "songclue-trivia",
    [string] $Image = "ghcr.io/mojofilter/song-clue-trivia:latest",
    [string] $TimeZone = "America/New_York",
    [string] $GhcrUsername = "",
    [string] $GhcrToken = ""
)

$ErrorActionPreference = "Stop"

function Assert-LastExit {
    param([string] $Step)
    if ($LASTEXITCODE -ne 0) {
        throw "$Step failed with exit code $LASTEXITCODE."
    }
}

Write-Host "Checking Azure CLI login..."
az account show --only-show-errors | Out-Null
if ($LASTEXITCODE -ne 0) {
    throw "Not logged in to Azure CLI. Run 'az login' and re-run this script."
}

Write-Host "Ensuring containerapp extension is installed..."
az extension add --name containerapp --upgrade --only-show-errors | Out-Null
Assert-LastExit "Install containerapp extension"

foreach ($provider in @("Microsoft.App", "Microsoft.OperationalInsights")) {
    $state = az provider show --namespace $provider --query "registrationState" -o tsv
    if ($state -ne "Registered") {
        Write-Host "Registering provider $provider..."
        az provider register --namespace $provider --wait --only-show-errors | Out-Null
        Assert-LastExit "Register $provider"
    }
}

Write-Host "Ensuring resource group '$ResourceGroup' in '$Location'..."
az group create --name $ResourceGroup --location $Location --only-show-errors | Out-Null
Assert-LastExit "Create resource group"

az containerapp env show --name $EnvironmentName --resource-group $ResourceGroup --only-show-errors *> $null
if ($LASTEXITCODE -ne 0) {
    Write-Host "Creating Container Apps environment '$EnvironmentName'..."
    az containerapp env create `
        --name $EnvironmentName `
        --resource-group $ResourceGroup `
        --location $Location `
        --only-show-errors | Out-Null
    Assert-LastExit "Create Container Apps environment"
}

$secretArgs = @(
    "songcluedb=$ConnectionString",
    "host-passcode=$HostPasscode"
)

$envArgs = @(
    "ConnectionStrings__songcluedb=secretref:songcluedb",
    "SongClue__HostPasscode=secretref:host-passcode",
    "SongClue__TimeZone=$TimeZone"
)

$registryArgs = @()
if (-not [string]::IsNullOrWhiteSpace($GhcrUsername) -and -not [string]::IsNullOrWhiteSpace($GhcrToken)) {
    $registryArgs = @(
        "--registry-server", "ghcr.io",
        "--registry-username", $GhcrUsername,
        "--registry-password", $GhcrToken
    )
}

az containerapp show --name $AppName --resource-group $ResourceGroup --only-show-errors *> $null
if ($LASTEXITCODE -ne 0) {
    Write-Host "Creating Container App '$AppName'..."
    az containerapp create `
        --name $AppName `
        --resource-group $ResourceGroup `
        --environment $EnvironmentName `
        --image $Image `
        --target-port 8080 `
        --ingress external `
        --transport auto `
        --cpu 0.25 `
        --memory 0.5Gi `
        --min-replicas 0 `
        --max-replicas 1 `
        --secrets $secretArgs `
        --env-vars $envArgs `
        @registryArgs `
        --only-show-errors | Out-Null
    Assert-LastExit "Create Container App"
}
else {
    Write-Host "Updating Container App '$AppName'..."
    if ($registryArgs.Count -gt 0) {
        az containerapp registry set `
            --name $AppName `
            --resource-group $ResourceGroup `
            --server ghcr.io `
            --username $GhcrUsername `
            --password $GhcrToken `
            --only-show-errors | Out-Null
        Assert-LastExit "Configure registry credentials"
    }

    az containerapp secret set `
        --name $AppName `
        --resource-group $ResourceGroup `
        --secrets $secretArgs `
        --only-show-errors | Out-Null
    Assert-LastExit "Update secrets"

    az containerapp update `
        --name $AppName `
        --resource-group $ResourceGroup `
        --image $Image `
        --cpu 0.25 `
        --memory 0.5Gi `
        --min-replicas 0 `
        --max-replicas 1 `
        --set-env-vars $envArgs `
        --only-show-errors | Out-Null
    Assert-LastExit "Update Container App"
}

$fqdn = az containerapp show `
    --name $AppName `
    --resource-group $ResourceGroup `
    --query "properties.configuration.ingress.fqdn" `
    -o tsv
Assert-LastExit "Read app FQDN"

Write-Host ""
Write-Host "Deployed successfully!" -ForegroundColor Green
Write-Host "URL: https://$fqdn"
Write-Host "Display entry: https://$fqdn/d"
