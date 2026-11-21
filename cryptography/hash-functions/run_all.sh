#!/bin/sh
set -e
dotnet build HashFunctions.slnx -c Release
dotnet run --project tests/DigestTests -c Release --no-build | diff - tests/expected/DigestTests.txt
dotnet run --project src/DigestDemo -c Release --no-build | diff - tests/expected/DigestDemo.txt
echo "C#: all checks passed"
