# Lokalna konfiguracja filtrów Git dla repozytorium Dungeon Sovereign (uruchom raz po klonowaniu).
# unity-cloud-ids: przy stagingu czyści organizationId i cloudProjectId w ProjectSettings.asset,
# aby identyfikatory konta Unity nie trafiały do publicznego repozytorium. Kopia robocza pozostaje bez zmian.
$ErrorActionPreference = 'Stop'
Set-Location (Split-Path -Parent $PSScriptRoot)
git config filter.unity-cloud-ids.clean "sed -E -e 's/^(  organizationId:).*/\1 /' -e 's/^(  cloudProjectId:).*/\1 /'"
git config filter.unity-cloud-ids.smudge cat
git config filter.unity-cloud-ids.required true
Write-Host 'PASS: filter unity-cloud-ids configured in .git/config'
