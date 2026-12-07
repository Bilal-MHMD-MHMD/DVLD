# DVLD: Driving & Vehicle License Department

A Windows desktop app that manages driving licenses, from the first application and tests to issuing, renewing, replacing and detaining a license.

I made it as the DVLD project of the [Programming Advices](https://programmingadvices.com) course.

**Built with:** C#, Windows Forms (.NET Framework 4.8), SQL Server, ADO.NET, 3-tier architecture

## How AI was used

I want to be clear about this:


This is a first version, and I may come back to improve it.

## What it does

| Area | Features |
|---|---|
| **License services** | New local license, renew, replace lost or damaged, release detained, international license, retake test |
| **Tests** | Vision, written, then street test, in that order |
| **People and drivers** | Add, edit, delete and search people. See a driver's full license history |
| **Users** | Login, permissions, freeze an account, change password |
| **Settings** | Fees, minimum age and validity for each license class |

### How a person gets a first license

1. Create an application. The system checks the person's age, and that they have no license or open application for the same class.
2. Pass the three tests in order. Retaking a failed test has an extra fee.
3. Issue the license. The person is now saved as a driver.

### Main rules

- **Renew:** only an expired license, and the vision test must be passed.
- **Replace:** only an active license that is not expired or detained. The old one is deactivated.
- **International license:** needs an active Class 3 license that is not expired or detained.
- **History:** applications, tests, licenses and detains record which user created them, and when.

## Architecture

| Layer | Project | Job |
|---|---|---|
| Presentation | `DVLDSystem` | The forms the user sees |
| Business | `DVLDSystem-Business` | The rules and checks |
| Data access | `DVLDSystem_DataAccess` | SQL queries and transactions |

`TestProject` is a console app that checks the main business rules against the database, then rolls everything back.

## Database

15 tables. The full script is in [`Database/DVLD_CreateDatabase.sql`](Database/DVLD_CreateDatabase.sql).

![Database diagram](docs/database-diagram.png)

## Run it

You need Windows, Visual Studio with .NET Framework 4.8, and SQL Server.

1. Create the database from the project folder. **Warning:** this deletes any existing database named `DVLD`.
   ```
   sqlcmd -S . -E -i Database\DVLD_CreateDatabase.sql
   ```
2. If your server is not `.` (for example `.\SQLEXPRESS`), use its name in the command above and in `DVLDSystem\App.config`.
3. Open `DVLDSystem.sln`, set **DVLD_WinForms** as the startup project, and press F5.
4. Log in with `admin` / `admin123`.

## Known limits

This is a learning project, not ready for real use:

- Passwords are hashed with SHA-256 but without a salt.



