# Skidbladnir.DataProtection.MongoDb

Local copy of the Data Protection provider from
[`AMEST/Skidbladnir`](https://github.com/AMEST/Skidbladnir/tree/a3241ba7569d9eae92ac88e69a8665bb6cbb914a/src/DataProtection/Skidbladnir.DataProtection.MongoDb).
The copyright of the upstream work is held by the same author; as the copyright
holder, the author dedicates this adaptation to the public domain (see [LICENSE](LICENSE)).

This project temporarily replaces the `Skidbladnir.DataProtection.MongoDB` 2.0.0
NuGet package so the compatibility changes can later be moved back upstream.

Changes from upstream:

- Target .NET 10 and reference `Microsoft.AspNetCore.App` from the shared framework.
- Reference MongoDB.Driver 3.14.0.
- Drop the `Skidbladnir.Modules` dependency and the unused `DataProtectionMongoModule`;
  only the `PersistKeysToMongoDb`/`AddDataProtectionMongoDb` extensions are used.
- Read keys with `Find(FilterDefinition<DbXmlKey>.Empty)` instead of the old
  `AsQueryable` signature, which throws `MissingMethodException` with both
  MongoDB.Driver 3.5.2 and 3.14.0 when using the published provider.
- Register the BSON class map with `TryRegisterClassMap` so multiple service
  providers can be created in one process.

The public registration API, collection names and BSON layout remain compatible:
`_id` is an ObjectId; `KeyId` and `Key` retain their original casing and contents.
Existing Data Protection keys do not require migration. `IXmlRepository` exposes
only synchronous methods, so this provider uses the synchronous driver API at
that framework boundary without blocking asynchronous tasks.

Regression tests are in `tests/LandingBuilder.IntegrationTests/XmlRepositoryTests.cs`.
