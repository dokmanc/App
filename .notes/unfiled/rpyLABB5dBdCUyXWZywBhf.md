# Explanation

`AddKeyedSingleton` registers one `IDbConnectionFactory` for the store currently being read from the `Databases` section. The key is `storeName`, such as `FDS` or `Safer`.

The function does not run during startup. Dependency injection calls it the first time something asks for that key. `RateRepository` does this with `[FromKeyedServices(DatabaseStores.Fds)]`. The list registration below does it for every saved name through `GetRequiredKeyedService`.

`serviceProvider` is the handle used to resolve the logger inside `CreateFactory`. The second parameter is the key again, and `_` discards it because `storeName` was already captured from the loop. `CreateFactory` receives that name, the store's `Provider`, and its `ConnectionString`, and returns an `OracleConnectionFactory` or a `SqlServerConnectionFactory`.

See [this](/src/App.Infrastructure/Data/RateRepository.cs#l27)