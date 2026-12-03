# PrepMeUp

PrepMeUp is a subscription for emergency supplies. A customer signs up and orders packages for the adults and children at home. The supplies last one year. Before they expire, we plan a new order with the same packages, so the customer always has fresh supplies.

We are group 3 in SW4PRJ4, 4th semester Software Technology at Aarhus University.

## What is in here

- `clients/apps/mobile` is the customer app. It is an Android app made with Expo.
- `clients/apps/admin` is the admin panel. It is a website made with React.
- `src` is the API. It is made with ASP.NET Core.
- `docs` is our report and the appendices.
- `tests` is our tests.

The database is SQL Server and the login is Keycloak. Both run in Docker.

## Try it

The system runs on our own server:

- Admin panel: https://prepmeup-admin.mosekjaer.com
- API: https://prepmeup-api.mosekjaer.com
- Login: https://keycloak.mosekjaer.com

The customer app is installed on an Android phone from a link that we send.

## Run it on your own computer

You need Docker, .NET 10 and Node.js.

First make a file called `.env` in this folder. Put two passwords in it. You choose them yourself:

```
MSSQL_SA_PASSWORD=<a strong password>
KEYCLOAK_ADMIN_PASSWORD=<another password>
```

Then start the system:

```
make up
```

Now the API runs on http://localhost:5001 and the login on http://localhost:8082.

To open the admin panel on http://localhost:5173:

```
make admin
```

To open the customer app on an Android emulator:

```
make android
make mobile
```

If the login page says "Invalid parameter: redirect_uri", start the app with localhost as the address instead. Run this in `clients/apps/mobile`, and open `exp://localhost:8081` in Expo Go on the emulator:

```
REACT_NATIVE_PACKAGER_HOSTNAME=localhost npx expo start
```

To stop everything again:

```
make down
```

`make help` shows all the commands.

## Run the tests

```
make check
```

This builds the code and runs all our tests. It is the same check that runs on GitHub before we merge.

## Read the report

The report is in the `docs` folder. `docs/README.md` explains how to build it as a PDF.
