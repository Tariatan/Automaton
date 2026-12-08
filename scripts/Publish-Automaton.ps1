$repositoryRoot = Split-Path -Parent $PSScriptRoot

Push-Location -LiteralPath $repositoryRoot -ErrorAction Stop
try {
    dotnet publish .\Automaton\Automaton.csproj -c Release -p:PublishProfile=FolderProfile -p:CopyOutputSymbolsToPublishDirectory=false
    $publishExitCode = $LASTEXITCODE
}
finally {
    Pop-Location
}

exit $publishExitCode
