# FoodShareUSA API storage

The API uses Entity Framework Core migrations to create and update its SQLite database at startup. The default database is `foodshareusa.db` in the API content directory. Set `ConnectionStrings__Orders` to a `Data Source` connection string to choose another location, for example:

```text
export ConnectionStrings__Orders='Data Source=/var/lib/foodshareusa/foodshareusa.db'
```

For deployments, point the connection string at a writable persistent volume and include the SQLite database and its journal files in backups. Do not commit database files; they contain application data and can include account and authentication records.

In development, demo records are seeded by default. Disable them with `DemoData__Enabled=false`.

The MAUI app stores its cart and pickup schedules in `foodshareusa-cart.db` under the platform's private app-data directory. Authentication tokens use the platform secure-storage API.
