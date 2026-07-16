# Order Processing Backend

.NET 10 API assessment split into Orders, Inventory and Payments services. It uses vertical slices, EF Core with SQLite, JWT auth and optional Redis caching.

## Running it

Run each service in its own terminal:

```powershell
dotnet run --project src/Inventory/Api --launch-profile http
```

```powershell
dotnet run --project src/Payments/Api --launch-profile http
```

```powershell
dotnet run --project src/Orders/Api --launch-profile http
```

Swagger:

| Service | API | Swagger |
| --- | --- | --- |
| Orders | `http://localhost:5017` | `http://localhost:5017/swagger` |
| Inventory | `http://localhost:5201` | `http://localhost:5201/swagger` |
| Payments | `http://localhost:5183` | `http://localhost:5183/swagger` |

For a local JWT, open `http://localhost:5017/dev/token` and copy the token into Swagger's **Authorize** box. The token lasts five minutes.

Run the tests with:

```powershell
dotnet test OrderProcessing.slnx
```

## Notes

- Development uses in-memory SQLite, so data is cleared when a service stops.
- Inventory is seeded with `product-001`, `product-002` and `product-003`.
- Payments of `10000` or more fail so the failed payment flow can be tested.
- Development uses memory caching. Redis can be enabled through `Caching:Provider` and `ConnectionStrings:Redis`.
- Connection strings, JWT settings and service URLs are kept in configuration and can be overridden with environment variables.
- `/health/live` checks the process. `/health/ready` checks its database and Redis when Redis is enabled.
- Inventory reservations and payment transaction IDs are safe to retry.
