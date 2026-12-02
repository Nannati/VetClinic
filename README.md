# Veterinary Clinic Appointment and Patient Tracking System (VetClinic)

| | |
|---|---|
| **Student No** | B231200574 |
| **Name** | Natnael Nigussu Tilahun |
| **Course Group** | A |
| **GitHub** | https://github.com/Nannati/VetClinic |

Sakarya University · Web Programming Course Project · Fall 2026-2027

---

## About the Project

VetClinic is a veterinary clinic appointment and patient tracking system built with ASP.NET Core MVC. The planned features are:

- **Clinic and services:** Working hours, and services such as examination, vaccination, dental cleaning and grooming, with their duration and price.
- **Veterinarians:** Specialties, the services they offer and their available hours.
- **Pet owners and pets:** Membership, several pets per owner (species, breed, birth date, weight), vaccination records and examination notes.
- **Appointments:** Checks for availability, service duration and time clashes. Appointments start as "Pending" and are approved or rejected by the admin or the veterinarian.
- **REST API:** Endpoints that filter with LINQ and return DTOs.
- **MCP server:** Tools that an AI assistant (Claude Desktop, VS Code etc.) can call.

## Roles

- **Admin:** Manages the whole system
- **Veterinarian (`Veteriner`):** Approves or rejects their own appointments and writes examination notes
- **Member, pet owner (`Uye`):** Manages their pets and books appointments

## Setup

1. Open `VetClinic.slnx` in Visual Studio 2026 and press **F5**.
2. On the first start, the app creates the database (`VetClinicDb`, SQL Server LocalDB) with migrations and adds sample data.

## Test Accounts

| Role | Email | Password |
|---|---|---|
| Admin | b231200574@sakarya.edu.tr | sau |
| Veterinarian | ayse.yilmaz@vetclinic.com | vet123 |
| Veterinarian | mehmet.kaya@vetclinic.com | vet123 |
| Member | uye@vetclinic.com | uye123 |

The sample member has a cat named "Pamuk" with two vaccination records.

## Technologies

- ASP.NET Core MVC (.NET 10 LTS), C#
- SQL Server
- Entity Framework Core (Code First, Migrations), LINQ
- ASP.NET Core Identity
- ModelContextProtocol.AspNetCore (MCP C# SDK)
- Bootstrap 5, HTML5, CSS3, JavaScript, jQuery

## Database Model (ER Diagram)

_Will be added during development._

## Screenshots

_Will be added during development._

## REST API Endpoints

_Will be added during development._

## MCP Tools

_Will be added during development._
