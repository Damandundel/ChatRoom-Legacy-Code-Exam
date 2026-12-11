# ChatRoom Legacy Code Exam

**Student:** Damian Georgiev
**Class:** 12B

Solution to the Software Engineering exam on maintaining legacy code. The
starting point was the supplied SoftUni ChatRoom skeleton
([upstream](https://github.com/Nik-Sun/ChatRoom-Legacy-Code-Exam)); this fork
upgrades it to .NET 10 LTS, extracts a service layer, adds automated tests and
completes room membership management. Exam instructions:
[docs/05.Working-with-Legacy-Code-Exam.docx](docs/05.Working-with-Legacy-Code-Exam.docx).

## Requirements

- **.NET 10 SDK** (built and tested with SDK 10.0.202; any 10.0.x SDK works).
- **SQL Server** for the web application. The default connection string uses
  SQL Server Express **LocalDB** on Windows (installed with Visual Studio's
  "ASP.NET and web development" workload, or the SQL Server Express installer).
- No database is needed for the tests; they use the EF Core InMemory provider.

## Local database setup

The connection string is in `ChatRoom.WebApp/appsettings.json`:

```json
"DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=ChatRoom;Trusted_Connection=True;MultipleActiveResultSets=true"
```

The application creates and seeds the `ChatRoom` database on first start
(`Database.EnsureCreated()`); there are no migrations to apply. To use another
SQL Server instance, override the connection string without committing
credentials, for example with user secrets:

```text
dotnet user-secrets --project ChatRoom.WebApp set "ConnectionStrings:DefaultConnection" "<your connection string>"
```

To start from fresh seed data, drop the `ChatRoom` database and run the app again.

## Build, test and run

From the solution directory:

```text
dotnet restore ChatRoom.sln
dotnet build ChatRoom.sln
dotnet test ChatRoom.sln
dotnet run --project ChatRoom.WebApp
```

The launch profile serves `https://localhost:13369` and `http://localhost:13370`.

Seeded demonstration accounts (password = username):

| Username | Password |
| --- | --- |
| guest | guest |
| guest2 | guest2 |
| maria | maria |

## Changes

### Upgrade to .NET 10 LTS

- All five projects retargeted from `net6.0` to `net10.0`.
- Package versions aligned; every EF Core / ASP.NET Core package now uses **10.0.16**:

| Package | Before | After |
| --- | --- | --- |
| Microsoft.EntityFrameworkCore | 6.0.11 | 10.0.16 |
| Microsoft.EntityFrameworkCore.SqlServer | 6.0.11 | 10.0.16 (WebApp only) |
| Microsoft.EntityFrameworkCore.InMemory | 7.0.0 | 10.0.16 |
| Microsoft.EntityFrameworkCore.Tools | 6.0.11 | 10.0.16 |
| Microsoft.AspNetCore.Identity.EntityFrameworkCore | 6.0.11 | 10.0.16 |
| Microsoft.AspNetCore.Identity.UI | 6.0.11 | 10.0.16 |
| Microsoft.AspNetCore.Diagnostics.EntityFrameworkCore | 6.0.11 | 10.0.16 |
| Microsoft.VisualStudio.Web.CodeGeneration.Design | 6.0.10 | 10.0.3 |
| Microsoft.NET.Test.Sdk | 17.1.0 | 18.13.0 |
| NUnit | 3.13.3 | 4.6.1 |
| NUnit3TestAdapter | 4.2.1 | 5.2.0 |
| NUnit.Analyzers | 3.3.0 | 4.15.0 |
| Moq | 4.18.3 | 4.20.72 |
| coverlet.collector | 3.1.2 | 10.1.1 |

- Removed obsolete or unneeded references:
  - `Microsoft.AspNetCore.Identity` 2.2.0 from `ChatRoom.Data` (an old ASP.NET
    Core 2.x package; Identity now comes from the shared framework and
    `Identity.EntityFrameworkCore`).
  - `Microsoft.EntityFrameworkCore.SqlServer` from `ChatRoom.Data` (only the
    web app picks the database provider).
  - `Microsoft.AspNetCore.Mvc.Razor.RuntimeCompilation` from the web app
    (referenced but never used, and obsolete in .NET 10).
- NUnit 4 analyzers require disposable fields to be disposed, so
  `UnitTestsBase` now disposes its `DbContext` in a `[TearDown]`.
- Known build warning: `Microsoft.VisualStudio.Web.CodeGeneration.Design`
  (design-time scaffolding only) pulls in `NuGet.Packaging`/`NuGet.Protocol`
  6.12.1, which NuGet flags as a low-severity advisory. It is not used at run time.

### Service layer

- `ChatRoom.Services` now holds all database access and business logic:
  - `IChatService` / `ChatService`: room details, lookup, create, edit, delete,
    owner and membership checks.
  - `IHomeService` / `HomeService`: rooms the current user belongs to.
  - `IMessageService` / `MessageService`: posting messages.
  - `IUserService` / `UserService`: candidate lists and adding/removing members.
- View and form models moved from `ChatRoom.WebApp/Models` to
  `ChatRoom.Services/Models` (namespaces `ChatRoom.Services.Models.*`).
  `UserFormModel` now carries a small `UserModel` (id and username) instead of
  the `ChatUser` entity, so views no longer receive password hashes and other
  Identity fields.
- Services are registered as scoped in `Program.cs`. Controllers depend only on
  the service interfaces and keep request handling, validation, authorization
  responses and redirects.
- All database operations are asynchronous (`ToListAsync`, `FirstOrDefaultAsync`,
  `AnyAsync`, `FindAsync`, `SaveChangesAsync`) and awaited through services and
  controller actions. No `Task.Run`, `.Result` or `.Wait()` was added.
- Deleting a room explicitly loads its members and messages so they are removed
  with it on every provider (SQL Server cascades in the database, the InMemory
  provider only cascades tracked entities).

### Room membership management

- **Add User** lists every user who is not yet a member; selecting one adds
  them to the room. Duplicate memberships are rejected.
- **Remove User** (new GET/POST actions and `RemoveUser.cshtml`) lists the
  room's members; selecting one removes them. The room owner is not listed and
  the service refuses to remove the owner, because an owner who is not a member
  could no longer open their own room.
- After a successful change the owner is redirected to the room's Details page,
  whose Members panel shows the updated list.
- The service enforces the rules itself: the room and the user must exist
  (404 otherwise), only the room owner may change membership (401), and
  duplicate adds, removing a non-member or removing the owner return 400
  without changing data.

### Behavior change: message posting

The original `MessagesController` let any logged-in user post into any room,
including rooms they were not a member of, and crashed with a database error
for a room that did not exist. Posting now returns 404 for a missing room and
401 for a non-member, matching the existing check on the Details page.

### Security: anti-forgery validation

The starter's MVC POST actions never validated the anti-forgery token that its
forms already send, so they were open to cross-site request forgery. A global
`AutoValidateAntiforgeryTokenAttribute` filter in `Program.cs` now rejects any
POST without a valid token (400). Normal use of the forms is unchanged.

### Tests

28 NUnit tests in `ChatRoom.Tests`, all based on `UnitTestsBase` and the
InMemory `TestDb`. Every provided test method is implemented, plus additional
tests for:

- room details, lookup, owner/membership checks, create, edit and delete
  (including missing rooms and cascade of messages and memberships);
- a user's rooms (including a user with none);
- message creation (including non-member and missing room);
- users available to add or remove, adding and removing members, duplicate
  adds, missing room or user, removing a non-member or the owner, and
  non-owners attempting to add or remove.

## Source

Original teaching material: SoftUni / Software University, Software Engineering
course, Working with Legacy Code exam skeleton. The original ChatRoom project
is at <https://github.com/SoftUni/ChatRoom>. Existing third-party license files
are retained in `ChatRoom.WebApp/wwwroot/lib`.
