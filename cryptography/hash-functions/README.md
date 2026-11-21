# MD5, SHA-1 and SHA-256 in C#

[![hash-functions](https://github.com/mycplus/csharp-examples/actions/workflows/hash-functions.yml/badge.svg)](https://github.com/mycplus/csharp-examples/actions/workflows/hash-functions.yml)

Companion code for [MD5, SHA-1 and SHA-256: Hash Functions in C, C++, Java, Python and C#](https://www.mycplus.com/computer-science/algorithms/md5-sha1-sha256-hash-functions/) on MYCPLUS: the three hashes and HMAC through `System.Security.Cryptography`, tested against the same vectors as the C and C++ implementations.

> For learning and testing. Never store passwords with a plain hash, and never build your own cryptography for real data: use a maintained library (OpenSSL, the platform's own crypto API) and, for passwords, a slow password hash such as Argon2id, scrypt or bcrypt.

| File | What it is |
| --- | --- |
| `src/DigestDemo/Program.cs` | Hashes three short messages; prints exactly what the C version prints |
| `tests/DigestTests/Program.cs` | Known answers, 306 message lengths, every split offset up to 130 bytes, HMAC-MD5/SHA-1/SHA-256, `FixedTimeEquals` |

The vectors are in `tests/vectors/`: the RFC 1321 and FIPS 180-4 examples, 306 message lengths generated with Python's `hashlib` (an independent implementation), and the RFC 4231 and RFC 2202 HMAC cases. `tests/vectors/` is identical in all five languages.

The .NET analyzers reject MD5 and SHA-1 with errors CA5351 and CA5350 when warnings are errors. The code suppresses them at the three call sites, with a comment, because MD5 and SHA-1 are the subject here. Do the same only when you must interoperate with an existing format.

## Build and run

```sh
dotnet build HashFunctions.slnx -c Release
dotnet run --project tests/DigestTests -c Release --no-build
dotnet run --project src/DigestDemo -c Release --no-build
```

## What the build checks

Builds on .NET 10 with analyzer warnings as errors on Linux, Windows and macOS; every vector passes; the demo prints exactly `tests/expected/DigestDemo.txt`; and the summary printed by the tests equals `tests/expected/DigestTests.txt`.
