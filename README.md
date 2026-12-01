A setup web application ready to be deployed for creating and managing multilingual glossary

Prerequisites
Backend
- .NET 10 SDK
- SQL Server 2019+
- dotnet-ef 9.x tool, only needed when changing the data model (`dotnet tool install --global dotnet-ef --version 9.0.23`)
Frontend
- Node.js 16+ with npm

Backend configuration

Settings are read from `appsettings.json`, then `appsettings.{Environment}.json`, then environment variables; later sources override earlier ones. In production (e.g. Azure App Service > Settings > Environment variables) set them as environment variables. 

Required (the backend will not start without them):

- `SQLSERVERHOST` - SQL Server host
- `SQLSERVERUSER` - Database username
- `SQLSERVERPASSWORD` - Database password
- `JwtKey` - Secret key for JWT tokens (use a long random string, 32+ characters)

Optional:

- `SQLSERVER_DATABASE` - Database name (default `glossarydb`)
- `SQLSERVERPORT` - SQL Server port (default `1433`)
- `SQLSERVER_TRUST_SERVER_CERTIFICATE` - Whether to trust the server certificate (default `false`; enable only for local development)
- `JwtIssuer` / `JwtAudience` - JWT issuer and audience (defaults `glossary-api` / `glossary-app`)
- `CAPTCHA_SECRET_KEY` - Google reCAPTCHA v2 secret key; suggestion submissions are rejected until it is set
- `ACS_EMAIL_CONNECTION_STRING` - Azure Communication Services Email connection string; required to send suggestion notifications

For local development, `appsettings.Development.json` contains sample credentials for a local SQL Server instance and Google's reCAPTCHA test key. Update the credentials to match your local server. It is only used when `ASPNETCORE_ENVIRONMENT=Development` (the default for `dotnet run`) and is not included in published builds.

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

To enable suggestion email notifications, create Azure Communication Services and Email Communication resources, connect the resources and a verified sending domain, and set the Communication Services connection string as `ACS_EMAIL_CONNECTION_STRING` in the backend environment. In the admin settings, configure the verified sender address and notification recipient address.




