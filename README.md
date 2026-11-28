# PrepMeUp

PrepMeUp is an emergency preparedness subscription. A customer creates an account and signs up with a first order, where the customer chooses a number of packages for adults and children. When the administrator marks an order as sent, it gets an expiry date one year later. 14 days before that date the system plans the next order with the same contents.

The project is made by group 3 in SW4PRJ4, 4th semester Software Technology at Aarhus University.

## Parts

| Part | Technology | Folder |
|---|---|---|
| Customer app | Expo (React Native, TypeScript) | `clients/apps/mobile` |
| Admin panel | React and Vite (TypeScript) | `clients/apps/admin` |
| API | ASP.NET Core Web API on .NET 10 with EF Core | `src` |
| Database | SQL Server in Docker | `docker-compose.yml` |
| Login | Keycloak in Docker | `infra/keycloak` |
| Report and appendices | LaTeX | `docs` |

## The deployed system

| Part | Address |
|---|---|
| API | https://prepmeup-api.mosekjaer.com |
| Admin panel | https://prepmeup-admin.mosekjaer.com |
| Keycloak | https://keycloak.mosekjaer.com |

The customer app is not on a server. It is built with EAS and installed on an Android phone from a link. Appendix 7.3 describes how the system is deployed.

## Run it locally

You need Docker, the .NET 10 SDK and Node.js.

1. Create a file called `.env` in the root with two passwords you choose yourself:

   ```
   MSSQL_SA_PASSWORD=<a strong password>
   KEYCLOAK_ADMIN_PASSWORD=<another password>
   ```

2. Start the API, the database and Keycloak:

   ```
   make up
   ```

   The API answers on http://localhost:5001 and Keycloak on http://localhost:8082.

3. Start the admin panel on http://localhost:5173:

   ```
   make admin
   ```

4. Start the customer app on an Android emulator:

   ```
   make android
   make mobile
   ```

`make help` lists all the commands. `make down` stops the system and keeps the data.

## Run the tests

```
make check
```

This runs the same steps as CI: it builds the backend, runs the unit and integration tests, and typechecks and tests the clients. The acceptance tests are described in `tests/acceptance/README.md` and the load test in `tests/load/README.md`.

## The report

The report and the appendices are in `docs`. `docs/README.md` describes how to build them.
