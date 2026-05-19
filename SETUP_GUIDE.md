# Smart Appointment & Queue Management System
## Complete Setup Guide — Step-by-Step

---

## STEP 1 — Create the Project in Visual Studio 2022

1. Open **Visual Studio 2022**
2. Click **"Create a new project"**
3. Choose **ASP.NET Core Web App (Model-View-Controller)**
4. Set project name: `SmartAppointment`
5. Target framework: **.NET 9.0**
6. Authentication type: **None** (we configure Identity manually — more control)
7. Click **Create**

---

## STEP 2 — Install NuGet Packages via PM Console

Go to **Tools → NuGet Package Manager → Package Manager Console** and run each line:

```powershell
# Entity Framework Core + SQL Server
Install-Package Microsoft.EntityFrameworkCore.SqlServer
Install-Package Microsoft.EntityFrameworkCore.Tools
Install-Package Microsoft.EntityFrameworkCore.Design

# ASP.NET Core Identity
Install-Package Microsoft.AspNetCore.Identity.EntityFrameworkCore
Install-Package Microsoft.AspNetCore.Identity.UI

# Scaffolding tools (for Identity pages)
Install-Package Microsoft.VisualStudio.Web.CodeGeneration.Design

# JSON serialization (used by Admin Dashboard charts)
Install-Package Newtonsoft.Json
```

---

## STEP 3 — Copy All Project Files

Copy all files from this package into your project, maintaining the folder structure:

```
SmartAppointment/
├── Areas/Identity/Pages/
├── Controllers/
├── Data/
├── Models/
├── Services/
├── ViewModels/
├── Views/
├── wwwroot/css/
├── wwwroot/js/
├── appsettings.json
└── Program.cs
```

---

## STEP 4 — Scaffold Identity UI (Login, Register, etc.)

In PM Console:

```powershell
# This generates the Identity Razor Pages into Areas/Identity/
dotnet aspnet-codegenerator identity \
  -dc SmartAppointment.Data.ApplicationDbContext \
  --files "Account.Login;Account.Register;Account.Logout;Account.Manage.Index;Account.ForgotPassword;Account.ResetPassword" \
  -u SmartAppointment.Models.ApplicationUser
```

> If `dotnet aspnet-codegenerator` is not found, install the global tool:
> ```
> dotnet tool install -g dotnet-aspnet-codegenerator
> ```

---

## STEP 5 — Create the Database Migration

In PM Console:

```powershell
# Create the initial migration (generates the SQL schema)
Add-Migration InitialCreate

# Apply the migration to the SQL Server database
Update-Database
```

This will:
- Create the database `QueueSystemDb` on your SQL Server instance
- Create all Identity tables (AspNetUsers, AspNetRoles, etc.)
- Create: CustomerProfiles, Staff, Services, Appointments, Queues, Notifications
- Seed the 5 initial services

---

## STEP 6 — Verify the Database

Open **SQL Server Management Studio (SSMS)**, connect to:
```
Server: LAPTOP-JIL4P4RC\SQLEXPRESS
Database: QueueSystemDb
```

You should see all tables created. The `Services` table will have 5 seeded rows.

---

## STEP 7 — Run the Application

Press **F5** in Visual Studio or:

```powershell
dotnet run
```

The application auto-runs `SeedData.SeedRolesAndAdminAsync()` on startup, which creates:

| Role     | Email                   | Password       |
|----------|-------------------------|----------------|
| Admin    | admin@smartqueue.com    | Admin@123456   |
| Staff    | staff@smartqueue.com    | Staff@123456   |

---

## STEP 8 — Test the System

### As Admin:
1. Login at `/Identity/Account/Login` with `admin@smartqueue.com` / `Admin@123456`
2. You'll be redirected to the **Admin Dashboard** with charts and KPIs
3. Go to **Users** → manage roles
4. Go to **Services** → create/edit services
5. Go to **Appointments** → view and update all bookings

### As Customer:
1. Register a new account at `/Identity/Account/Register`
2. You'll be automatically assigned the **Customer** role
3. Go to **Book Appointment** → select service, date, time slot (loaded via AJAX)
4. Go to **Queue Tracker** → see your real-time position (auto-refreshes every 15s)

### As Staff:
1. Login as `staff@smartqueue.com` / `Staff@123456`
2. Go to **Queue Control Panel** → Click "Call Next Customer"
3. Mark customers as Done or Skip

---

## STEP 9 — Add Staff Profile for the Demo Staff User

After the Staff user is created by seed, you need to create their Staff profile:

Option A — SQL:
```sql
INSERT INTO Staff (UserId, Specialization, YearsExperience, IsAvailable, WorkStartTime, WorkEndTime)
SELECT Id, 'General Services', 3, 1, '09:00:00', '17:00:00'
FROM AspNetUsers WHERE Email = 'staff@smartqueue.com'
```

Option B — Add a Staff Profile creation UI in the Admin panel (extend `AdminController`).

---

## Future Migrations (after model changes)

```powershell
# Any time you change a Model class:
Add-Migration <DescriptiveName>
Update-Database

# Revert last migration:
Update-Database <PreviousMigrationName>
Remove-Migration
```

---

## Project Architecture Summary

```
User Request
    │
    ▼
[ Razor View ] ──── AJAX ──→ [ Controller Action ]
                                       │
                              [ Service Layer ]
                              (AppointmentService,
                               QueueService)
                                       │
                              [ Repository / EF Core ]
                                       │
                              [ SQL Server Database ]
```

## Key Routes

| URL                         | Role       | Description                  |
|-----------------------------|------------|------------------------------|
| /                           | Public     | Landing page                 |
| /Home/Dashboard             | Customer   | Customer dashboard           |
| /Appointment/Book           | Customer   | Book appointment             |
| /Appointment/MyAppointments | Customer   | Booking history              |
| /Queue/Track                | Customer   | Real-time queue position     |
| /Queue/Board                | Public     | Live queue display board     |
| /Staff/Dashboard            | Staff      | Staff daily overview         |
| /Staff/QueuePanel           | Staff      | Queue control panel          |
| /Admin/Dashboard            | Admin      | Admin dashboard + charts     |
| /Admin/Users                | Admin      | User management              |
| /Admin/Services             | Admin      | Service CRUD                 |
| /Admin/Appointments         | Admin      | All appointments + filters   |
| /Notification/Index         | All        | In-app notifications         |

---
*SmartQueue — Built with ASP.NET Core MVC + .NET 9 + Entity Framework Core + Bootstrap 5*
