# Changelog

## 0.1.0

- Add the shared once-per-database setup engine keyed by provider, scope and database name, with single-flight concurrency, a direct synchronous gate with a wait timeout, waiter cancellation, failure retry and Warning logging.
