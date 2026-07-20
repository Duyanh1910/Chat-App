# NuGet Central Package Management conversion

## 1. Conversion overview

- Scope: `ChatApp.sln` at the repository root.
- Projects converted: 7 SDK-style projects.
- Package versions centralized: 10 unique packages.
- Skipped projects or packages: none.
- MSBuild version properties inlined or removed: none.
- Central management is enabled by `Directory.Packages.props`.

All package references that existed before the conversion retain the same resolved versions. Two direct packages were intentionally added to `ChatApp.WebApi` as part of the API work: the built-in ASP.NET Core OpenAPI generator and a patched OpenAPI.NET dependency.

## 2. Version conflict resolutions

No package ID used conflicting versions across projects, so no `VersionOverride` or conditional package version was required.

During OpenAPI setup, `Microsoft.AspNetCore.OpenApi` initially resolved vulnerable transitive package `Microsoft.OpenApi` 2.0.0. It was promoted to a direct centrally managed dependency at 2.7.5, the patched 2.x version recommended for GHSA-v5pm-xwqc-g5wc. A final transitive vulnerability audit reports no vulnerable packages.

## 3. Package comparison — baseline vs. result

### Changes

| Project | Package | Before | After | Status |
| --- | --- | --- | --- | --- |
| ChatApp.WebApi.csproj | Microsoft.AspNetCore.OpenApi | — | 10.0.9 | Added to generate the development OpenAPI document |
| ChatApp.WebApi.csproj | Microsoft.OpenApi | — | 2.7.5 | Added as a direct pin to replace vulnerable transitive version 2.0.0 |

### Unchanged

| Project | Package | Version |
| --- | --- | --- |
| ChatApp.Application.csproj | FastEndpoints | 8.3.0-beta.15 |
| ChatApp.Application.csproj | Microsoft.EntityFrameworkCore | 10.0.10 |
| ChatApp.Infrastructure.csproj | Microsoft.EntityFrameworkCore | 10.0.10 |
| ChatApp.Infrastructure.csproj | Npgsql.EntityFrameworkCore.PostgreSQL | 10.0.3 |
| ChatApp.WebApi.csproj | FastEndpoints | 8.3.0-beta.15 |
| ChatApp.WebApi.csproj | Microsoft.EntityFrameworkCore.Design | 10.0.0 |
| ChatApp.Application.UnitTests.csproj | coverlet.collector | 6.0.4 |
| ChatApp.Application.UnitTests.csproj | FastEndpoints | 8.3.0-beta.15 |
| ChatApp.Application.UnitTests.csproj | Microsoft.NET.Test.Sdk | 17.14.1 |
| ChatApp.Application.UnitTests.csproj | xunit | 2.9.3 |
| ChatApp.Application.UnitTests.csproj | xunit.runner.visualstudio | 3.1.4 |
| ChatApp.Domain.UnitTests.csproj | coverlet.collector | 6.0.4 |
| ChatApp.Domain.UnitTests.csproj | FastEndpoints | 8.3.0-beta.15 |
| ChatApp.Domain.UnitTests.csproj | Microsoft.NET.Test.Sdk | 17.14.1 |
| ChatApp.Domain.UnitTests.csproj | xunit | 2.9.3 |
| ChatApp.Domain.UnitTests.csproj | xunit.runner.visualstudio | 3.1.4 |
| ChatApp.Api.IntegrationTests.csproj | coverlet.collector | 6.0.4 |
| ChatApp.Api.IntegrationTests.csproj | FastEndpoints | 8.3.0-beta.15 |
| ChatApp.Api.IntegrationTests.csproj | Microsoft.NET.Test.Sdk | 17.14.1 |
| ChatApp.Api.IntegrationTests.csproj | xunit | 2.9.3 |
| ChatApp.Api.IntegrationTests.csproj | xunit.runner.visualstudio | 3.1.4 |

## 4. Risk assessment

**[Moderate risk]** The CPM conversion itself is version-neutral for every pre-existing direct package, and clean restore/build succeeded. The result intentionally adds two OpenAPI packages; one is explicitly pinned to a patched version after a high-severity advisory was detected. Backend and frontend test suites were run after the changes.

## 5. Follow-up items

1. Consider aligning `Microsoft.EntityFrameworkCore.Design` 10.0.0 with the EF Core runtime package family at 10.0.10 in a separate dependency update, with migration tooling validation.
2. Add command-handler tests to `ChatApp.Application.UnitTests`; the project currently discovers zero tests.
3. Review package release notes before future version bumps; CPM now provides a single update location.

## 6. Artifacts and how to use them

- `baseline.binlog`: MSBuild binary log captured before CPM conversion.
- `after-cpm.binlog`: clean MSBuild binary log captured after conversion and API changes.
- `baseline-packages.json`: machine-readable package snapshot before CPM.
- `after-cpm-packages.json`: machine-readable package snapshot after CPM.
- `convert-to-cpm.md`: this shareable conversion report.

Use the JSON snapshots to review resolved direct dependencies and the binlogs for detailed MSBuild troubleshooting. Run `dotnet test ChatApp.sln` after future package changes.
