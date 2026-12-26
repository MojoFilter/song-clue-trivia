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

# Invoke Azure CLI's bundled python.exe directly on Windows to bypass cmd.exe (az.cmd),
# which otherwise splits Neon URIs and passcodes on '&' and other shell metacharacters.
$azCmdInfo = Get-Command az -ErrorAction Stop
$azPython = $null
if ($azCmdInfo.Source -like "*.cmd") {
    $candidate = Join-Path (Split-Path (Split-Path $azCmdInfo.Source -Parent) -Parent) "python.exe"
    if (Test-Path $candidate) {
        $azPython = $candidate
    }
}

function Invoke-Az {
    param([string[]] $Arguments)
    if ($azPython) {
        & $azPython -IBm azure.cli @Arguments
    }
    else {
        & $azCmdInfo.Source @Arguments
    }
}

function Assert-LastExit {
    param([string] $Step)
    if ($LASTEXITCODE -ne 0) {
        throw "$Step failed with exit code $LASTEXITCODE."
    }
}

Write-Host "Checking Azure CLI login..."
Invoke-Az @("account", "show", "--only-show-errors") | Out-Null
if ($LASTEXITCODE -ne 0) {
    throw "Not logged in to Azure CLI. Run 'az login' and re-run this script."
}

Write-Host "Ensuring containerapp extension is installed..."
Invoke-Az @("extension", "add", "--name", "containerapp", "--upgrade", "--only-show-errors") | Out-Null
Assert-LastExit "Install containerapp extension"

foreach ($provider in @("Microsoft.App", "Microsoft.OperationalInsights")) {
    $state = Invoke-Az @("provider", "show", "--namespace", $provider, "--query", "registrationState", "-o", "tsv")
    if ($state -ne "Registered") {
        Write-Host "Registering provider $provider..."
        Invoke-Az @("provider", "register", "--namespace", $provider, "--wait", "--only-show-errors") | Out-Null
        Assert-LastExit "Register $provider"
    }
}

Write-Host "Ensuring resource group '$ResourceGroup' in '$Location'..."
Invoke-Az @("group", "create", "--name", $ResourceGroup, "--location", $Location, "--only-show-errors") | Out-Null
Assert-LastExit "Create resource group"

$envCount = Invoke-Az @("containerapp", "env", "list", "--resource-group", $ResourceGroup, "--query", "[?name=='$EnvironmentName'] | length(@)", "-o", "tsv", "--only-show-errors")
Assert-LastExit "List Container Apps environments"
if ([int]$envCount -eq 0) {
    Write-Host "Creating Container Apps environment '$EnvironmentName'..."
    Invoke-Az @(
        "containerapp", "env", "create",
        "--name", $EnvironmentName,
        "--resource-group", $ResourceGroup,
        "--location", $Location,
        "--only-show-errors"
    ) | Out-Null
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

$appCount = Invoke-Az @("containerapp", "list", "--resource-group", $ResourceGroup, "--query", "[?name=='$AppName'] | length(@)", "-o", "tsv", "--only-show-errors")
Assert-LastExit "List Container Apps"
if ([int]$appCount -eq 0) {
    Write-Host "Creating Container App '$AppName'..."
    $createArgs = @(
        "containerapp", "create",
        "--name", $AppName,
        "--resource-group", $ResourceGroup,
        "--environment", $EnvironmentName,
        "--image", $Image,
        "--target-port", "8080",
        "--ingress", "external",
        "--transport", "auto",
        "--cpu", "0.25",
        "--memory", "0.5Gi",
        "--min-replicas", "0",
        "--max-replicas", "1",
        "--secrets"
    ) + $secretArgs + @("--env-vars") + $envArgs + $registryArgs + @("--only-show-errors")

    Invoke-Az $createArgs | Out-Null
    Assert-LastExit "Create Container App"
}
else {
    Write-Host "Updating Container App '$AppName'..."
    if ($registryArgs.Count -gt 0) {
        Invoke-Az @(
            "containerapp", "registry", "set",
            "--name", $AppName,
            "--resource-group", $ResourceGroup,
            "--server", "ghcr.io",
            "--username", $GhcrUsername,
            "--password", $GhcrToken,
            "--only-show-errors"
        ) | Out-Null
        Assert-LastExit "Configure registry credentials"
    }

    $secretSetArgs = @(
        "containerapp", "secret", "set",
        "--name", $AppName,
        "--resource-group", $ResourceGroup,
        "--secrets"
    ) + $secretArgs + @("--only-show-errors")

    Invoke-Az $secretSetArgs | Out-Null
    Assert-LastExit "Update secrets"

    $updateArgs = @(
        "containerapp", "update",
        "--name", $AppName,
        "--resource-group", $ResourceGroup,
        "--image", $Image,
        "--cpu", "0.25",
        "--memory", "0.5Gi",
        "--min-replicas", "0",
        "--max-replicas", "1",
        "--set-env-vars"
    ) + $envArgs + @("--only-show-errors")

    Invoke-Az $updateArgs | Out-Null
    Assert-LastExit "Update Container App"
}

$fqdn = Invoke-Az @(
    "containerapp", "show",
    "--name", $AppName,
    "--resource-group", $ResourceGroup,
    "--query", "properties.configuration.ingress.fqdn",
    "-o", "tsv"
)
Assert-LastExit "Read app FQDN"

Write-Host ""
Write-Host "Deployed successfully!" -ForegroundColor Green
Write-Host "URL: https://$fqdn"
Write-Host "Display entry: https://$fqdn/d"
