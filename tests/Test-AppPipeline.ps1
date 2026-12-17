#Requires -Version 7.4
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
function Assert([bool]$Condition,[string]$Message) { if (-not $Condition) { throw $Message } }
$source = Get-Content (Join-Path $root '.github/workflows/release.yml') -Raw
Assert ($source.Contains("'refs/heads/main'") -and $source.Contains("'workflow_dispatch'") -and $source.Contains("-cne 'publish'")) 'Only an explicit main publication is supported.'
Assert ($source.Contains('uses: ./.github/workflows/ci.yml')) 'App CI must precede publication.'
Assert ($source -notmatch 'APP_CI_|deploy-application.ps1|setup-helm|setup-kubectl|access_only|publish_only|send-release|deploy-app-remote|DEPLOY_SSH_KEY|sudo |StrictHostKeyChecking=no|insecure-skip-tls') 'Publication must not have a direct cluster deployment path or credentials.'
$publisher = Get-Content (Join-Path $root 'publish-app.ps1') -Raw
Assert ($publisher -match 'deploy\\publish-app\.ps1' -and $publisher.Contains("-AppKey 'sales-plattform'")) 'The common publisher must receive the Sales application key.'
$publishJob = [regex]::Match($source, '(?ms)^  publish:\s*(?<body>.*?)(?=^  \w+:|\z)').Groups['body'].Value
Assert ($publishJob.Contains('environment: application-release') -and $publishJob.Contains('needs: [validate, ci]')) 'The protected publish job must run after validation and CI.'
Assert ($source.Contains('^[a-f0-9]{40}$') -and $publishJob.Contains('ref: ${{ needs.validate.outputs.tooling_ref }}')) 'Use the reviewed platform tooling commit.'
$build = [regex]::Match($publishJob, '(?ms)^      - name: Build and publish.*?(?=^      - |\z)').Value
$notify = [regex]::Match($publishJob, '(?ms)^      - name: Notify.*?(?=^      - |\z)').Value
$receiptArgument = '-ReceiptDirectory $env:RECEIPT_DIRECTORY'
Assert ($build.Contains('./app/publish-app.ps1 -Phase BuildPublish') -and $build.Contains($receiptArgument)) 'Build and publish through the common entry with a saved receipt.'
$buildHasRegistryCredentials = $build.Contains('vars.CENTRAL_REGISTRY_USERNAME') -and $build.Contains('secrets.CENTRAL_REGISTRY_TOKEN')
Assert ($buildHasRegistryCredentials -and $build -notmatch 'APP_PUBLISHER_CLIENT_SECRET') 'Image building must receive only the scoped registry and package credentials.'
Assert ($notify.Contains('./app/publish-app.ps1 -Phase Notify') -and $notify.Contains($receiptArgument)) 'Notify through the common entry with the same receipt.'
Assert ($notify.Contains('secrets.APP_PUBLISHER_CLIENT_SECRET')) 'Notify using the protected app publisher identity.'
Assert ($notify -notmatch 'CENTRAL_REGISTRY_TOKEN|docker/|packages: write') 'Notification must not receive registry publishing credentials.'
foreach ($use in [regex]::Matches($source,'uses: ([^\s#]+)')) {
    Assert ($use.Groups[1].Value -match '^\./\.github/workflows/ci.yml$|^[a-zA-Z0-9_/-]+@[a-f0-9]{40}$') 'Pin external actions by commit.'
}
Assert ($publishJob.Contains('name: ${{ steps.receipt.outputs.previous }}') -and $publishJob.Contains('name: application-publication-${{ github.run_attempt }}')) 'Retries must recover the preceding publication receipt and preserve the current one.'
Assert ($source.Contains('cancel-in-progress: false')) 'Do not interrupt a running publication.'
Write-Host 'sales-plattform: main publication, shared publisher, protected credentials, retry receipts and absence of cluster access passed.'
