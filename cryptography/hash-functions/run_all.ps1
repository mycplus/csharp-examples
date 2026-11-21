# Run:  .\run_all.ps1
dotnet build HashFunctions.slnx -c Release *> dotnet-build.log
if ($LASTEXITCODE -ne 0) { Write-Output "C#: build FAILED (see dotnet-build.log)"; exit 1 }
dotnet run --project tests/DigestTests -c Release --no-build
if ($LASTEXITCODE -ne 0) { Write-Output "C#: tests FAILED"; exit 1 }
Write-Output "C#: build and tests passed"
