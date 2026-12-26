# Contributing

Describe the expected result and include the smallest input that reproduces a bug. Use synthetic fixtures for private data. Keep changes focused and include a regression test.

Run these commands with .NET 10 from the repository root. CI checks Linux, Windows and macOS.

```sh
dotnet run --project tests -c Release
dotnet pack src -c Release -o build
```
