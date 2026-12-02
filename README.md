<div align="center">

# 🏥 MediCare

### Clinic management, appointment booking and queue analytics

A full clinic operations system built with ASP.NET Core MVC and Clean Architecture.<br>
It runs a clinic's day from booking to the doctor's room: appointments, the live waiting queue, walk-ins, medical records, prescriptions, and queue performance measured from real data.

[![Live demo](https://img.shields.io/badge/Live%20demo-medicare58.runasp.net-0A66C2?style=for-the-badge&logo=googlechrome&logoColor=white)](https://medicare58.runasp.net)

Built at **[YAT Learning Solution](https://www.yatlearning.com/)**, under the supervision of **[Eng. Ayed Ali Ayed Ali](https://www.linkedin.com/in/ayed-ali/)**.

![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white)
![ASP.NET Core MVC](https://img.shields.io/badge/ASP.NET%20Core-MVC-512BD4?logo=dotnet&logoColor=white)
![EF Core](https://img.shields.io/badge/EF%20Core-10.0-6DB33F)
![SQL Server](https://img.shields.io/badge/SQL%20Server-CC2927?logo=microsoftsqlserver&logoColor=white)
![Bootstrap](https://img.shields.io/badge/Bootstrap-5-7952B3?logo=bootstrap&logoColor=white)
[![tests](https://github.com/Nour5080/MediCare58/actions/workflows/tests.yml/badge.svg)](https://github.com/Nour5080/MediCare58/actions/workflows/tests.yml)
![xUnit](https://img.shields.io/badge/tests-1%2C000%2B%20xUnit-5E2B97)
![Architecture](https://img.shields.io/badge/architecture-Clean-0F766E)
![Languages](https://img.shields.io/badge/languages-English%20%7C%20%D8%A7%D9%84%D8%B9%D8%B1%D8%A8%D9%8A%D8%A9%20(RTL)-0A66C2)

</div>

---

## Table of contents

- [Why MediCare](#why-medicare)
- [Highlights](#highlights)
- [Screenshots](#screenshots)
- [Try the live demo](#try-the-live-demo)
- [Features](#features)
- [Roles](#roles)
- [Architecture](#architecture)
- [Tech stack](#tech-stack)
- [Getting started](#getting-started)
- [Configuration](#configuration)
- [Testing](#testing)
- [Project structure](#project-structure)
- [Security](#security)
- [Documentation](#documentation)
- [License](#license)
- [Team](#team)

---

## Why MediCare

Most booking apps stop at the calendar. MediCare covers what happens after that: the clinic is full, scheduled patients and walk-ins arrive at the same time, a patient is late, and a doctor has to leave early.

It brings **Patients, Doctors, Receptionists and Administrators** into one system and treats the clinic as a **queue**. Every arrival, call, consultation start and completion is recorded, so waiting times and doctor utilization are measured instead of guessed.

```mermaid
flowchart LR
    P[Patient] -->|Books online| R[Reception]
    R -->|Confirms, checks in, runs the queue| D[Doctor]
    D -->|Writes the visit and prescription| M[Medical records]
    A[Admin] -->|Monitors| Q[Queue analytics]
    Q -.->|Measured λ, μ, ρ, Wq| A
```

---

## Highlights

| | |
|---|---|
| 🗓️ **Smart booking** | Slot-based booking per doctor, with double-booking prevented at the database level |
| ⏱️ **Live queue** | Check-in, *Call Next*, walk-ins with doctor approval, grace periods and automatic No-Show |
| 🩺 **Medical records** | Visits, addenda, printable A4 prescriptions and secure file attachments |
| 📊 **Queue analytics** | Measured λ, μ, ρ, Wq, Ws, Lq, Ls with an M/G/1 reference model and Little's Law check |
| 🔐 **Hardened security** | Email verification, forgot-password reset, lockout, rate limiting, forced password change, resource-level policies |
| 🌍 **Arabic and English** | One-click language switch with a full right-to-left layout, translated pages, validation messages and emails |
| 🌗 **Polished UI** | Responsive Bootstrap 5 design, light and dark themes, Arabic and Latin fonts |
| ✅ **Well tested** | 1,000+ unit, authorization and in-process integration tests, run on every push |
| 🚀 **Deployed** | Running in production at [medicare58.runasp.net](https://medicare58.runasp.net) |

---

## Screenshots

| | |
|:---:|:---:|
| ![Doctor statistics](docs/screenshots/doctor-statistics.png)<br>**Doctor statistics**: waiting time, workload and no-shows measured from the desk | ![Busy hours, dark theme](docs/screenshots/busy-hours-dark.png)<br>**Busy hours** (dark theme): booked vs. actual arrivals per hour |
| ![Booking calendar](docs/screenshots/booking-calendar.png)<br>**Booking calendar**: a doctor's open days and working hours | ![Find a doctor](docs/screenshots/find-a-doctor.png)<br>**Find a doctor** by specialization, day or name |
| ![Patient appointments](docs/screenshots/patient-appointments.png)<br>**My appointments**: pending, confirmed, moved and cancelled visits | ![Medical history](docs/screenshots/medical-history.png)<br>**Medical history** with diagnoses and prescriptions |

<p align="center"><img src="docs/screenshots/home.png" alt="MediCare home page" width="80%"><br><b>Home page</b></p>

---

## Try the live demo

The app is live at **[medicare58.runasp.net](https://medicare58.runasp.net)**.

- **As a patient:** choose *Create an account*, sign up with an Egyptian mobile number and verify your email with the 6-digit code. You can then find a doctor and request an appointment.
- **As staff (Reception, Doctor, Admin):** staff accounts are created by the clinic, so they can't be self-registered. The screenshots above show those screens, and you can run them locally with the demo data in [Getting started](#5-add-demo-data-optional-development-only).

---

## Features

### 🗓️ Appointments and scheduling
- Find doctors by specialization, name and available date, and book from a calendar on the doctor's page.
- Patient bookings stay **Pending** until Reception confirms them. Bookings made by Reception or Admin are **Confirmed** right away.
- Double bookings and overlapping bookings for the same patient are blocked by a unique index, a serializable check and a retry.
- Patients can cancel or reschedule up to the day before the visit. Reception and Admin can also act on the same day, with a reason, and reschedule atomically.
- Doctors manage weekly working hours, dated breaks and holidays. Schedule changes that would break existing bookings are refused.
- **Appointment duration changes take an effective date.** Past days keep the old length, and future bookings are re-timed in place onto the new slot grid, in the same order. The schedule page gives slot-length advice backed by simulations.

### ⏱️ Live queue
- Check-in for scheduled patients and FIFO registration for walk-ins, with one queue entry per attendance attempt.
- **Call / Call Next** serves checked-in scheduled patients by appointment time first, then approved walk-ins in FIFO order.
- Every walk-in needs a **doctor approval**. The approval is single-use and valid for that clinic day.
- **Grace period** = 3 × the expected consultation duration, anchored to the scheduled start. A patient who doesn't arrive in time is marked **No-Show**.
- **Working-hour extensions:** Reception requests one, the doctor approves it, and availability updates automatically.
- **Doctor leaves early:** the remaining time is blocked, affected patients go onto a worklist with a contact log, and unresolved appointments are cancelled as *clinic unavailable*, not as a No-Show.
- A live board for Reception and a queue ticket for each patient.

### 🩺 Medical operations
- One visit record per attendance attempt. It can be edited on the visit day; after that only addenda are allowed.
- Prescriptions with multiple items and an active window, printed on a framed A4 sheet with the doctor's details, numbered medicines and a signature area.
- Medical attachments (PDF, JPEG, PNG) stored **outside `wwwroot`** and downloadable only by authorized users.
- Full patient medical history, visible only to the patient and their treating doctors.
- When a patient is called, the doctor's queue page shows their history beside the patient card: current medications, recent visits with diagnoses and prescriptions, and a link to the full record.

### 📊 Queue analytics
- Measured **λ, μ, ρ, Wq, Ws, Lq, Ls**, utilization, no-show rate and walk-in throughput.
- An **M/G/1 (Pollaczek–Khinchine)** reference model shown when ρ < 1, plus a **Little's Law** consistency check.
- A busy-hours chart comparing scheduled and actual arrivals per clinic-local hour.
- A clinic dashboard for Admin and per-doctor statistics.
- The model and its assumptions are written up in [`docs/ANALYTICS_MODEL.md`](docs/ANALYTICS_MODEL.md) and reviewed in [`docs/QUEUEING_MODEL_REVIEW.md`](docs/QUEUEING_MODEL_REVIEW.md).

### 🔔 Notifications and email
- In-app notifications for bookings, confirmations, cancellations, disruptions, reminders and staff requests.
- New patient sign-ups are verified with an emailed **6-digit code**.
- **Forgot password** on the sign-in page emails a temporary password to the account's confirmed address, and the user must change it at the next sign-in. Admin accounts and accounts without a confirmed email are never reset, a 10-minute per-account cooldown applies, and the page answers the same for every input so it never reveals which accounts exist.
- Staff password resets by Admin email a temporary password as well.
- The verification and temporary-password emails are sent in the language the user chose.

### 🌍 Arabic and English
- A language switch (**EN | ع**) sits next to the theme switch in the header, on both the public and signed-in layouts. The choice is remembered in a cookie.
- Switching to Arabic flips the whole page to **right-to-left**: the `lang` and `dir` attributes, the Bootstrap RTL stylesheet and the layout all follow.
- Text uses `IStringLocalizer`, with the English sentence as the key and one Arabic resource file. A missing translation falls back to the English text, so a page is never blank.
- Dates, month names, queue status badges, validation messages, status alerts and client-side script messages follow the language. Phone numbers, times and counts keep Latin digits so forms and scripts keep working.
- Translated so far: layout and navigation, home, privacy, error pages, account pages, doctor browsing and booking, appointments, medical history, prescriptions (including the print page) and notifications.
- The Doctor, Reception, Admin and analytics screens are still English-only and are the next phase.

### ⚙️ Background maintenance
A hosted job runs every `Clinic:Maintenance:IntervalMinutes`. It processes disruptions, applies the grace period and No-Show rules, cleans up stale queue entries, resolves the previous day's appointments and sends reminders.

### 🎨 Interface
- A responsive Bootstrap 5 interface in English and Arabic (right-to-left), with Arabic and Latin fonts served locally.
- A "Premium Medical" identity: deep navy, royal blue and cyan, a heart-and-cross logo, and custom illustrations on the sign-in, sign-up and home pages.
- Animated light and dark themes, with each user's choice remembered.
- An account pop-up in the top bar for every role: profile, password change, a shortcut for that role, and sign out.
- Clinic-local times in 12-hour format everywhere. UTC is never shown.

### ✍️ Validation
- Styled validation messages replace the browser's built-in bubbles on every form.
- Mobile numbers get exact messages: how many digits are missing or extra, a missing leading 0, a non-Egyptian number, or a prefix other than 010, 011, 012 or 015.
- Reception's patient search accepts part of a number, a full number or a name, explains empty results, and offers to create the patient when a full number isn't registered.
- Sign-in explains mistakes in each field and warns when Caps Lock is on, while a failed sign-in stays generic so the page never reveals which accounts exist.
- The same rules run in the browser (`site.js`) and on the server (`InputChecks`).

---

## Roles

| Role | What they can do |
|---|---|
| **Admin** | Create Doctor and Receptionist accounts, reset staff passwords, deactivate staff, manage specializations and clinic settings, view clinic-wide analytics |
| **Doctor** | Manage their own schedule and profile, approve walk-ins and working-hour extensions, call patients and run consultations, write records and prescriptions, view their own statistics |
| **Receptionist** | Create patient accounts, book and confirm appointments, check patients in, register walk-ins, record disruptions, follow the live queue board |
| **Patient** | Sign up with an Egyptian mobile number and a verified email, book, cancel and reschedule appointments, view medical history, prescriptions and notifications |

The first Admin account is created only from secure configuration. Staff accounts start with a temporary password that is shown once and must be changed at the first sign-in.

---

## Architecture

The solution follows **Clean Architecture**. Dependencies point inward, and business rules live in the domain and application layers, not in controllers or views.

```mermaid
flowchart TD
    Web[MediCare.Web<br/>MVC controllers, views, middleware] --> Infra[MediCare.Infrastructure<br/>EF Core, Identity, email, background jobs]
    Web --> App
    Infra --> App[MediCare.Application<br/>Services, use cases, abstractions]
    App --> Domain[MediCare.Domain<br/>Entities, enums, invariants]
    Tests[MediCare.Tests] -.-> Web
```

| Project | Responsibility |
|---|---|
| `MediCare.Domain` | Entities such as `Appointment`, `QueueEntry`, `Doctor`, `Patient`, `MedicalRecord`, `Prescription` and `DoctorDisruption`, with their invariants. No framework dependencies. |
| `MediCare.Application` | Application services, authorization policies, analytics calculations, and the interfaces that infrastructure implements. |
| `MediCare.Infrastructure` | `MediCareDbContext`, EF Core migrations, ASP.NET Core Identity, the clinic clock and time zone, email, file storage, demo data and maintenance jobs. |
| `MediCare.Web` | MVC controllers and Razor views, rate limiting, security headers, and the middleware that enforces password changes and email verification. |
| `MediCare.Tests` | xUnit unit tests, authorization tests, and in-process integration tests against a disposable LocalDB database. |

---

## Tech stack

| Area | Technology |
|---|---|
| Runtime | .NET 10 (SDK `10.0.401`, pinned in `global.json`) |
| Web | ASP.NET Core MVC, Razor, Bootstrap 5 (with RTL), vanilla JavaScript |
| Localization | ASP.NET Core request localization, `IStringLocalizer` with `.resx` resources (English and Egyptian Arabic) |
| Data | Entity Framework Core 10, SQL Server / LocalDB |
| Identity | ASP.NET Core Identity with role-based authorization and custom policies |
| Email | SMTP (Gmail) for verification codes and password resets |
| Testing | xUnit, `Microsoft.AspNetCore.Mvc.Testing`, coverlet |
| Hosting | IIS (MonsterASP.NET) with SQL Server |

---

## Getting started

### Prerequisites

- [.NET SDK 10.0.401](https://dotnet.microsoft.com/download) or a later feature band
- SQL Server LocalDB (included with Visual Studio), or any SQL Server instance
- The EF Core CLI:

```powershell
dotnet tool install --global dotnet-ef
```

### 1. Clone the repository

```powershell
git clone https://github.com/Nour5080/MediCare58.git
cd MediCare58
```

### 2. Set the bootstrap Admin (User Secrets)

The first Admin is never stored in the repository. Set it with User Secrets. The password must be at least 12 characters and include uppercase, lowercase, digit and symbol characters.

```powershell
dotnet user-secrets set "BootstrapAdmin:Email" "admin@example.com" --project MediCare.Web
dotnet user-secrets set "BootstrapAdmin:Password" "<a strong password>" --project MediCare.Web
dotnet user-secrets set "BootstrapAdmin:FullName" "Clinic Administrator" --project MediCare.Web
```

Optionally, set an SMTP app password to send real emails. Without it, verification codes are written to the console log.

```powershell
dotnet user-secrets set "Email:Password" "<SMTP app password>" --project MediCare.Web
```

### 3. Create the database

Migrations are not applied automatically at startup. Apply them once:

```powershell
dotnet ef database update --project MediCare.Infrastructure --startup-project MediCare.Web
```

The SQL for each migration is also kept in [`artifacts/`](artifacts), so it can be reviewed before running it on a shared or production database.

### 4. Run the application

```powershell
dotnet run --project MediCare.Web --launch-profile https
```

Open `https://localhost:7090` (or `http://localhost:5279`) and sign in with the Admin account you configured.

### 5. Add demo data (optional, Development only)

```powershell
dotnet run --project MediCare.Web -- --seed-demo
```

This adds 7 doctors, 3 receptionists and 60 patients, with six weeks of appointments, queue history, medical records and notifications, then exits. Locally, every demo account uses the password `Demo@Clinic2026`. Reception signs in as `reception.demo@medicare.test`, and patients sign in with numbers from `01009000001` to `01009000060`.

To put a fresh live queue on today's board for the demo doctors:

```powershell
dotnet run --project MediCare.Web -- --seed-demo-today
```

---

## Configuration

`appsettings.json` holds the shared defaults, and `appsettings.Development.json` holds the local development values.

| Key | Description | Development value |
|---|---|---|
| `ConnectionStrings:MediCare` | SQL Server connection string | LocalDB, database `MediCare` |
| `Clinic:TimeZoneId` | Clinic time zone. **Required**, there is no code default. | `Africa/Cairo` |
| `Clinic:WalkInAdmissionApproval:PendingDurationMinutes` | How long a walk-in approval request stays pending | `30` |
| `Clinic:Maintenance:IntervalMinutes` | How often the background maintenance job runs | `5` |
| `MedicalFiles:StoragePath` | Folder for medical attachments. Must be outside `wwwroot`. | `App_Data/medical-files` |
| `MedicalFiles:MaxFileSizeBytes` | Maximum attachment size | `10485760` (10 MB) |
| `RateLimiting:Auth` / `RateLimiting:Register` | Request limits for sign-in and sign-up | 10 per minute / 5 per hour |
| `Site:PublicBaseUrl` | The public address put into emailed links. It is used instead of the request's Host header, which a client can forge. Leave it empty in development. | empty |
| `AllowedHosts` | Host names the site answers to | `localhost` |
| `Email:*` | SMTP sender settings. Set the password with User Secrets or environment variables only. | — |
| `BootstrapAdmin:*` | First Admin account. Set it with User Secrets or environment variables only. | — |

---

## Testing

```powershell
dotnet test MediCare.slnx
```

The suite has **1,000+ tests** (more than 1,000 test cases from 846 test methods): domain and service unit tests, authorization tests for every role, hand-computed analytics tests, localization and language-switch tests, and integration tests. The integration tests start the real web application in-process against a **disposable LocalDB database** that is created and deleted automatically, so LocalDB must be available on the machine.

GitHub Actions runs the whole suite on Windows with LocalDB on every push and pull request to `main` ([`.github/workflows/tests.yml`](.github/workflows/tests.yml)).

---

## Project structure

```
MediCare.slnx
├── MediCare.Domain/           Entities and enums
├── MediCare.Application/      Services, abstractions, policies, analytics
├── MediCare.Infrastructure/   DbContext, migrations, Identity, email, maintenance jobs
├── MediCare.Web/              Controllers, views, middleware, static assets
├── MediCare.Tests/            Unit and integration tests
├── artifacts/                 SQL review scripts for migrations
└── docs/                      Business, technical and analytics documentation
```

---

## Security

- Role-based authorization plus resource-level policies, such as `MedicalRecordAccessPolicy` for medical data.
- Passwords of at least 12 characters, and account lockout for 15 minutes after 5 failed attempts.
- Email verification for patient sign-ups, and temporary passwords that must be changed at the next sign-in, both enforced by middleware.
- Deactivating an account changes its security stamp, which ends its open sessions.
- Forgot password never resets Admin accounts or accounts without a confirmed email, has a per-account cooldown, and answers the same for every input.
- Emailed links use the configured public address instead of the request's Host header, and `AllowedHosts` is limited to the live site and localhost.
- Rate limiting on sign-in and sign-up.
- Anti-forgery validation on every form, hardened authentication cookies and security headers.
- Medical files are stored outside the web root and served only after an authorization check.
- No secrets in the repository. The bootstrap Admin and SMTP password come from User Secrets or environment variables.

> **Known limitation:** a patient's phone number is their username but is not verified by SMS yet, so Reception should confirm a patient's identity at the first visit.

---

## Documentation

| Document | Contents |
|---|---|
| [`docs/BUSINESS_IDEA.md`](docs/BUSINESS_IDEA.md) | Business requirements and model |
| [`docs/TECHNICAL_SPECIFICATION.md`](docs/TECHNICAL_SPECIFICATION.md) | Technical specification and phases |
| [`docs/ANALYTICS_MODEL.md`](docs/ANALYTICS_MODEL.md) | Queue metrics, formulas and model assumptions |
| [`docs/QUEUEING_MODEL_REVIEW.md`](docs/QUEUEING_MODEL_REVIEW.md) | Review of the queueing model and its fixes |
| [`docs/analysis/`](docs/analysis) | Before/after and slot-length simulations |
| [`docs/DECISIONS.md`](docs/DECISIONS.md) | Confirmed business rules and design decisions |
| [`docs/PROJECT_CONTEXT.md`](docs/PROJECT_CONTEXT.md) | Current system summary |
| [`docs/PROGRESS.md`](docs/PROGRESS.md) | Phase checklist |
| [`docs/WORK_LOG.md`](docs/WORK_LOG.md) | Development history |

---

## License

Released under the [MIT License](LICENSE).

---

## Team

<div >

MediCare was built at **[YAT Learning Solution](https://www.yatlearning.com/)**, under the supervision of **[Eng. Ayed Ali](https://www.linkedin.com/in/ayed-ali/)**.

| # | Team member |
|:---:|:---|
| 1 | **Nour Mohamed Mahmoud** |
| 2 | **Georgette Nagy** |
| 3 | **Rehab Ezzat** |
| 4 | **Mohamed Shaaban** |
| 5 | **Alaa Osama** |

| 🏢 Company | 👨‍🏫 Instructor |
|:---:|:---:|
| **[YAT Learning Solution](https://www.yatlearning.com/)** | **[Eng. Ayed Ali](https://www.linkedin.com/in/ayed-ali/)** |


[![GitHub](https://img.shields.io/badge/GitHub-Nour5080-181717?logo=github&logoColor=white)](https://github.com/Nour5080)

<br>

If you find this project useful, consider giving it a ⭐

</div>
