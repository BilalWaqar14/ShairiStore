namespace ShairiStore.Documents
# ShairiStore UAT Deployment Plan

## 1. Purpose

Deploy ShairiStore to a Windows Cloud 2 server for client UAT testing.

Application components:

- React frontend
- .NET 8 API
- MySQL database
- IIS web server
- Uploaded files stored outside the application directory
- Public domain: `www.shairisons.pk`

## 2. Target Architecture

```text
Client browser
    |
    | HTTPS: https://www.shairisons.pk
    v
IIS
    |-- React static files
    |-- /api/* reverse proxy
    v
.NET 8 API
    |
    | 127.0.0.1:3306
    v
MySQL Server
```

Recommended locations:

```text
React UI: https://www.shairisons.pk
.NET API: https://www.shairisons.pk/api
MySQL:    127.0.0.1:3306 only
Uploads:  C:\AppStorage\Uploads
API app:  C:\Apps\ShairiStore\Api
UI app:   C:\Apps\ShairiStore\Web
Source:   C:\Deploy\ShairiStore
```

The browser must not call the server by public IP. DNS should point the domain to the public IP, and the frontend should use the domain-based HTTPS URL.

## 3. Values Required Before Deployment

| Item | Value |
|---|---|
| Server public IP | `<SERVER_PUBLIC_IP>` |
| Git repository | `https://github.com/BilalWaqar14/ShairiStore` |
| Git branch | `develop` |
| UAT domain | `www.shairisons.pk` |
| Root domain | `shairisons.pk` |
| MySQL database | `shairistore` |
| MySQL application user | `shairistore_app` |
| API project path | `<CONFIRM_FROM_REPOSITORY>` |
| React project path | `<CONFIRM_FROM_REPOSITORY>` |
| Database migration method | `<EF_MIGRATION_OR_SQL_SCRIPT>` |
| Maximum upload size | `<CONFIRM_REQUIRED_SIZE>` |

Never store passwords, JWT keys, tokens, or SSL private keys in this file.

## 4. Security Requirements

- Rotate any credentials previously committed to Git.
- Do not use the MySQL `root` account from the application.
- Do not expose MySQL port `3306` publicly.
- Do not expose the Git repository through IIS.
- Do not run IIS from the Git source directory.
- Do not put production secrets in `appsettings.json` committed to Git.
- Restrict RDP to trusted administrator IP addresses or VPN access.
- Do not use the server public IP as the frontend API URL.

## 5. DNS Configuration

Create these records with the domain provider:

```text
shairisons.pk       A       <SERVER_PUBLIC_IP>
www.shairisons.pk  A       <SERVER_PUBLIC_IP>
```

Verify from a workstation:

```powershell
nslookup shairisons.pk
nslookup www.shairisons.pk
```

Both records should resolve to the Windows server public IP.

## 6. Windows Server Preparation

Install and configure:

- Windows updates
- IIS
- IIS URL Rewrite
- .NET 8 ASP.NET Core Hosting Bundle
- Git
- MySQL Server
- MySQL Workbench, optionally
- .NET 8 SDK only if builds are performed on the server

MySQL Workbench is only an administration client. MySQL Server is required for the database service.

Verify installations:

```powershell
dotnet --info
git --version
mysql --version
```

Allow inbound traffic only for required services:

```text
TCP 80   HTTP
TCP 443  HTTPS
RDP      Restricted to trusted administrator IP addresses
```

Do not allow public inbound access to TCP port `3306`.

## 7. Create Application Directories

Run PowerShell as Administrator:

```powershell
New-Item -ItemType Directory -Force -Path C:\Deploy\ShairiStore
New-Item -ItemType Directory -Force -Path C:\Apps\ShairiStore\Api
New-Item -ItemType Directory -Force -Path C:\Apps\ShairiStore\Web
New-Item -ItemType Directory -Force -Path C:\AppStorage\Uploads
New-Item -ItemType Directory -Force -Path C:\AppStorage\Backups
New-Item -ItemType Directory -Force -Path C:\AppLogs
```

The source repository must not be the IIS public web root.

## 8. Obtain the Source Code

```powershell
git clone --branch develop --single-branch `
  https://github.com/BilalWaqar14/ShairiStore.git `
  C:\Deploy\ShairiStore

Set-Location C:\Deploy\ShairiStore
git rev-parse HEAD
git status
```

The working tree should be clean before publishing. Use a short-lived credential or deploy key for a private repository. Do not place a Git token in this document or shell history.

## 9. Configure MySQL

Create the database:

```sql
CREATE DATABASE shairistore
  CHARACTER SET utf8mb4
  COLLATE utf8mb4_unicode_ci;
```

Create a restricted application user instead of using `root`:

```sql
CREATE USER 'shairistore_app'@'localhost'
  IDENTIFIED BY '<STRONG_DATABASE_PASSWORD>';

GRANT SELECT, INSERT, UPDATE, DELETE, CREATE, ALTER, INDEX, REFERENCES
  ON shairistore.*
  TO 'shairistore_app'@'localhost';

FLUSH PRIVILEGES;
```

Review required permissions before applying them. Test the connection:

```powershell
mysql -u shairistore_app -p -h 127.0.0.1 -P 3306 shairistore
```

Confirm that the MySQL service starts automatically after a Windows restart.

## 10. Database Schema Deployment

Identify whether the project uses Entity Framework Core migrations, a database initialization routine, or a manually maintained SQL script.

Do not apply an unreviewed schema change directly to UAT. For EF Core, generate and review a script before applying it:

```powershell
dotnet ef migrations script `
  --project <API_PROJECT_PATH> `
  --startup-project <API_PROJECT_PATH> `
  --configuration Release `
  --output C:\AppStorage\Backups\shairistore-schema.sql
```

Record the database version, migration/script name, date applied, and deployed Git commit.

## 11. Publish the .NET 8 API

```powershell
Set-Location C:\Deploy\ShairiStore

dotnet restore
dotnet build --configuration Release --no-restore
dotnet publish <API_PROJECT_PATH> `
  --configuration Release `
  --output C:\Apps\ShairiStore\Api
```

Confirm that the published directory contains the API DLL and `web.config`. Do not run the API from the Git source directory in IIS.

## 12. Configure API Settings Securely

Use IIS environment variables or another secure server configuration method. Required settings include:

```text
ConnectionStrings__DefaultConnection
JwtSettings__Key
JwtSettings__Issuer
JwtSettings__Audience
JwtSettings__DurationMinutes
AllowedHosts
ASPNETCORE_ENVIRONMENT
```

Recommended non-secret values:

```text
ASPNETCORE_ENVIRONMENT=Production
AllowedHosts=www.shairisons.pk;shairisons.pk
JwtSettings__Issuer=ShairiStore
JwtSettings__Audience=ShairiStore
JwtSettings__DurationMinutes=60
```

Use a secure production connection string:

```text
server=127.0.0.1;port=3306;database=shairistore;user=shairistore_app;password=<SECURE_PASSWORD>;
```

Do not put the actual password or JWT key in this deployment plan.

If email or SMS features are enabled, configure their credentials separately. Otherwise disable them for UAT and ensure they do not prevent application startup.

## 13. Configure Upload Storage

Use:

```text
C:\AppStorage\Uploads
```

Keep the upload directory outside the IIS web root, API publish directory, and Git repository. Grant the IIS application-pool identity only the required read/write/modify permissions.

Verify that:

- Uploaded files cannot execute as scripts.
- File names are generated by the server.
- File extensions and MIME types are validated.
- Maximum file size is enforced by both the API and IIS.
- Unauthorized users cannot download private files.
- Uploads are included in backups.

## 14. Configure the React Frontend

The preferred same-domain API URL is:

```text
/api
```

The frontend must not use `localhost`, `127.0.0.1`, or the server public IP.

Build the frontend using the project's package manager:

```powershell
Set-Location <FRONTEND_PROJECT_PATH>
npm ci
npm run build
```

Copy only the generated production files to:

```text
C:\Apps\ShairiStore\Web
```

Configure IIS SPA fallback routing so direct navigation and browser refresh work for routes such as `/products`, `/orders`, and `/reports`.

## 15. Configure IIS

Create a dedicated application pool for the API:

```text
Managed pipeline mode: Integrated
.NET CLR version: No Managed Code
```

Configure:

```text
IIS site physical path: C:\Apps\ShairiStore\Web
API publish path:       C:\Apps\ShairiStore\Api
```

Recommended routing:

```text
https://www.shairisons.pk/       -> React files
https://www.shairisons.pk/api/   -> .NET API
```

The API should listen locally and should not be directly exposed on an unrestricted public port. If IIS terminates HTTPS, verify forwarded-header configuration so the API correctly detects HTTPS.

## 16. Configure SSL

Install a valid certificate for `www.shairisons.pk` and `shairisons.pk`, then bind it to the IIS HTTPS site.

Configure:

- HTTP-to-HTTPS redirection
- HTTPS binding on port 443
- Correct host name
- SNI if required
- Certificate renewal process

Test:

```text
https://www.shairisons.pk
```

Do not enable HSTS until HTTPS, redirects, API calls, uploads, downloads, and authentication have been tested.

## 17. Logging and Disk Management

Configure application and IIS log rotation. Logs must not contain database passwords, JWT keys, authentication tokens, SMTP passwords, SMS keys, or sensitive customer data.

Monitor free disk space because the Cloud 2 server has limited storage. Do not store the only copy of backups on the application server.

## 18. Backups

Back up both:

```text
MySQL database
C:\AppStorage\Uploads
```

Store backups outside the server. Recommended minimum retention is 7 to 30 daily backups. Perform at least one restore test before client UAT.

Record the backup location, schedule, retention period, restore instructions, and last successful restore test.

## 19. UAT Verification Checklist

### DNS and HTTPS

- [ ] `shairisons.pk` resolves to the server
- [ ] `www.shairisons.pk` resolves to the server
- [ ] HTTPS certificate is valid
- [ ] HTTP redirects to HTTPS
- [ ] No browser certificate warnings

### Frontend

- [ ] React application loads
- [ ] Browser refresh works on application routes
- [ ] Frontend does not call `localhost`
- [ ] Frontend does not call the public IP
- [ ] Browser console has no CORS errors
- [ ] Static files load correctly

### API

- [ ] API starts successfully through IIS
- [ ] API health endpoint works, if available
- [ ] Login works
- [ ] Authorization works
- [ ] Token expiration works
- [ ] API errors do not expose stack traces
- [ ] API logs do not expose secrets

### Database

- [ ] Database schema is current
- [ ] Application uses the restricted database user
- [ ] Create, read, update, and delete operations work
- [ ] MySQL restarts successfully
- [ ] Port 3306 is not publicly accessible

### Files

- [ ] Image uploads work
- [ ] PDF uploads work
- [ ] Excel uploads work
- [ ] File downloads work
- [ ] Invalid file types are rejected
- [ ] Oversized files are rejected
- [ ] Uploads survive an application restart

### Backup

- [ ] Database backup completes
- [ ] Upload backup completes
- [ ] Backups exist outside the server
- [ ] At least one restore has been tested

## 20. Rollback Plan

Before every deployment:

1. Record the current Git commit.
2. Back up the database.
3. Back up uploaded files.
4. Record the current API and frontend publish directories.

If the new deployment fails:

```powershell
Set-Location C:\Deploy\ShairiStore
git checkout <PREVIOUS_COMMIT>
```

Republish the previous API version and restore the previous frontend files. Database rollback must be reviewed carefully because UAT data may be lost.

## 21. Deployment Record

| Item | Value |
|---|---|
| Deployment date | `<DATE>` |
| Deployed Git branch | `develop` |
| Deployed Git commit | `<COMMIT_SHA>` |
| Database migration/script | `<MIGRATION_OR_SCRIPT>` |
| API URL | `https://www.shairisons.pk/api` |
| UI URL | `https://www.shairisons.pk` |
| Backup verified | `<YES/NO>` |
| Restore tested | `<YES/NO>` |
| Deployed by | `<NAME>` |
| Known issues | `<LIST>` |

## 22. Information to Provide During Deployment Assistance

Provide this plan, the current Git branch/commit, API and frontend project paths, frontend build command, database migration method, DNS status, IIS status, .NET 8 Hosting Bundle status, MySQL Server status, and relevant build/IIS/application logs.

Never provide administrator passwords, database passwords, JWT keys, Git tokens, or SSL private keys. Credentials must never be pasted into chat.
