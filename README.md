A setup web application ready to be deployed for creating and managing multilingual glossary

Prerequisites
Backend
- .NET 10 SDK
- MySQL Server (8.x)+
- dotnet-ef 9.x tool, only needed when changing the data model (`dotnet tool install --global dotnet-ef --version 9.0.23`)
Frontend
- Node.js 16+ with npm

Backend configuration

Settings are read from `appsettings.json`, then `appsettings.{Environment}.json`, then environment variables; later sources override earlier ones. In production (e.g. Azure App Service > Settings > Environment variables) set them as environment variables. Never commit production secrets to the repository.

Required (the backend will not start without them):

- `MYSQLHOST` - MySQL server host
- `MYSQLUSER` - Database username
- `MYSQLPASSWORD` - Database password
- `JwtKey` - Secret key for JWT tokens (use a long random string, 32+ characters)

Optional:

- `MYSQL_DATABASE` - Database name (default `glossarydb`)
- `MYSQLPORT` - MySQL port (default `3306`)
- `JwtIssuer` / `JwtAudience` - JWT issuer and audience (defaults `glossary-api` / `glossary-app`)
- `CAPTCHA_SECRET_KEY` - Google reCAPTCHA v2 secret key; suggestion submissions are rejected until it is set

For local development, `appsettings.Development.json` contains values for a local MySQL server (`root` / `password`) and Google's reCAPTCHA test key. It is only used when `ASPNETCORE_ENVIRONMENT=Development` (the default for `dotnet run`) and is not included in published builds.

Run the Backend
  - navigate to backend/glossaryApi folder
  - Run command:
    - dotnet run
  - Database migrations are applied automatically on startup (the database is created if it does not exist)
  - After changing the data model, add a migration with `dotnet ef migrations add <Name>`

Run Frontend
 - navigate to frontend folder
 - Run commands:
   - npm install
   - npm start

The first time you run the application set up the admin account at `http://<frontend_host>/login`




