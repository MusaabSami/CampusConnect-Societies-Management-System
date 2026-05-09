# Societies Management System

Desktop-based Societies Management System for a university campus, implemented with C# Windows Forms and SQL Server.

## Features

- Secure account creation and login for students, society heads, and admins.
- Student society browsing, membership applications, event registration, tickets, feedback, and announcements.
- Society profile management, membership approvals, member lists, event management, task assignment, reports, and announcements.
- Admin account management, society approval/suspension/deletion, event approvals, activity monitoring, and university-wide reports.
- SQL Server schema with constraints, foreign keys, indexes, seed users, sample societies, and a sample event.

## Setup

1. Open SQL Server Management Studio.
2. Run `database/schema.sql`.
3. Open `SocietiesManagementSystem.sln` in Visual Studio.
4. Check the connection string in `SocietiesManagementSystem/App.config`.
5. Build and run the project.

Default logins:

| Role | Email | Password |
| --- | --- | --- |
| Admin | `admin@sms.local` | `admin123` |
| Student | `student@sms.local` | `student123` |
| Society Head | `head@sms.local` | `head123` |

## Project Structure

```text
SMM_Project/
  SocietiesManagementSystem.sln
  SocietiesManagementSystem/
    App.config
    Program.cs
    MainForm.cs
    Infrastructure/
      Crypto.cs
      Database.cs
      InputDialog.cs
      Session.cs
  database/
    schema.sql
    sample_queries.sql
  report/
    SocietiesManagementSystem_Report.md
```
