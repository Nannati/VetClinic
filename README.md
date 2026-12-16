# Veterinary Clinic Appointment and Patient Tracking System (VetClinic)

| | |
|---|---|
| **Student No** | B231200574 |
| **Name** | Natnael Nigussu Tilahun |
| **Course Group** | A |
| **GitHub** | https://github.com/Nannati/VetClinic |

Sakarya University · Web Programming Course Project · Fall 2026-2027

![Home page](docs/screenshots/home.jpg)

---

## About the Project

VetClinic is a veterinary clinic appointment and patient tracking system built with ASP.NET Core MVC.

- **Clinic and services:** Working hours for each day, and services such as examination, vaccination, dental cleaning and grooming, each with a duration and price.
- **Veterinarians:** Profile photo, specialties, the services they offer and their weekly working hours.
- **Pet owners and pets:** Membership, several pets per owner (species, breed, birth date, weight, photo), vaccination records with next dose dates, and the vet's examination notes.
- **Appointments:** Members see the free times of every vet and book one. The system checks the clinic's and the vet's hours, the service duration, past dates and clashes with other appointments. New appointments are "Pending" until the admin or the vet approves or rejects them. If nobody answers before the appointment time, the request becomes "Expired" automatically. The admin can move an upcoming appointment to another vet, day or time; the same booking rules are checked again. After the visit the vet completes the appointment with an examination note.
- **REST API:** JSON endpoints that use DTOs, filter with LINQ and return the correct status codes.
- **MCP server:** Tools an AI assistant can call to see free times and vaccine dates, and to book appointments.

## Roles

| Role | What they can do |
|---|---|
| **Admin** | Manages clinic hours, services, specialties and veterinarians; approves, rejects, edits (moves to another vet, day or time) or deletes any appointment |
| **Veterinarian** (`Veteriner`) | Sees their own schedule, approves or rejects their appointments, writes examination notes |
| **Member** (`Uye`, pet owner) | Manages their pets and vaccinations, books and cancels appointments, reads examination notes |

Every user only sees their own data. Asking for another user's pet or appointment gives **404 Not Found**, on the website, in the API and in MCP.

## Setup

**Requirements**

- **.NET 10 SDK**. `global.json` selects it, because a newer preview SDK on the same computer fails to build the Razor views.
- **SQL Server LocalDB** (installed with Visual Studio's "ASP.NET and web development" workload). The connection string is in `VetClinic/appsettings.json`.

**With Visual Studio 2026**

1. Open `VetClinic.slnx` and press **F5**.

**From the command line**

```bash
git clone https://github.com/Nannati/VetClinic.git
cd VetClinic/VetClinic
dotnet run
```

Then open **http://localhost:5099**.

On the first start the app applies the EF Core migrations, which creates the `VetClinicDb` database, and adds the sample data below. No `dotnet ef` command is needed. To start again from a clean database, delete `VetClinicDb` (for example with `sqllocaldb` or SQL Server Object Explorer) and run the app again.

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
- SQL Server LocalDB
- Entity Framework Core 10 (Code First, Migrations), LINQ
- ASP.NET Core Identity (roles, login cookie) and personal access tokens for the API
- ModelContextProtocol.AspNetCore (MCP C# SDK)
- Bootstrap 5 with a custom navy and blue theme, HTML5, CSS3, JavaScript, jQuery (client-side validation)
- Fonts: Raleway (headings), Inter (text), Amatic SC (handwritten labels)

## Project Structure

| Folder | Contents |
|---|---|
| `Models/` | Database entities and view models |
| `Data/` | `ApplicationDbContext`, migrations, roles and sample data |
| `Services/` | Service layer: all business rules (booking checks, owner checks...). Used by the MVC controllers, the REST API and the MCP tools |
| `Controllers/` | MVC pages for members and vets |
| `Controllers/Api/` | REST API controllers |
| `Areas/Admin/` | Admin panel |
| `Api/` | DTOs and the access token login handler |
| `Mcp/` | MCP tools |
| `wwwroot/images/` | Home page photos, service and vet photos, background shapes |

## Database Model (ER Diagram)

```mermaid
erDiagram
    AspNetUsers ||--o{ Pet : owns
    AspNetUsers ||--o| Veterinarian : "is a"
    AspNetUsers ||--o{ ApiToken : has
    Pet ||--o{ Vaccination : has
    Pet ||--o{ Appointment : "booked for"
    Veterinarian ||--o{ Appointment : handles
    ClinicService ||--o{ Appointment : "booked as"
    Appointment ||--o| ExaminationNote : has
    Veterinarian }o--o{ Specialty : has
    Veterinarian }o--o{ ClinicService : offers
    Veterinarian ||--o{ VetAvailability : "works in"
    Clinic ||--o{ ClinicWorkingHour : "is open"

    AspNetUsers {
        string Id PK
        string FullName
        string Email
    }
    Pet {
        int Id PK
        string OwnerId FK
        string Name
        string Species
        string Breed
        date BirthDate
        decimal WeightKg
        string PhotoPath
    }
    Vaccination {
        int Id PK
        int PetId FK
        string VaccineName
        date DateGiven
        date NextDoseDate
        string Notes
    }
    Veterinarian {
        int Id PK
        string UserId FK
        string Title
        string Bio
        string PhotoPath
    }
    Specialty {
        int Id PK
        string Name
    }
    ClinicService {
        int Id PK
        string Name
        string Description
        int DurationMinutes
        decimal Price
        bool IsActive
    }
    VetAvailability {
        int Id PK
        int VeterinarianId FK
        int DayOfWeek
        time StartTime
        time EndTime
    }
    Appointment {
        int Id PK
        int PetId FK
        int VeterinarianId FK
        int ClinicServiceId FK
        datetime StartTime
        datetime EndTime
        int DurationMinutes
        decimal Price
        int Status
        string OwnerNote
        string RejectionReason
    }
    ExaminationNote {
        int Id PK
        int AppointmentId FK
        string Diagnosis
        string Treatment
        string Notes
    }
    Clinic {
        int Id PK
        string Name
        string Address
        string Phone
    }
    ClinicWorkingHour {
        int Id PK
        int ClinicId FK
        int DayOfWeek
        time OpenTime
        time CloseTime
        bool IsClosed
    }
    ApiToken {
        int Id PK
        string UserId FK
        string Name
        string TokenHash
        datetime LastUsedAt
    }
```

- The appointment keeps its own copy of the duration and price, so changing a service later doesn't change old appointments.
- Appointment status: `Pending`, `Approved`, `Rejected`, `Completed`, `Cancelled`, `Expired`. A background task marks requests that are still pending when their time comes as `Expired`.
- The many-to-many tables between veterinarians and specialties/services are created by EF Core.

## Screenshots

| | |
|---|---|
| **Log in:** login and register pages ![Log in](docs/screenshots/login.jpg) | **Member dashboard:** upcoming visits, pets and reminders for vaccines due soon ![Member dashboard](docs/screenshots/member-dashboard.jpg) |
| **Booking:** pick the pet, the service and a day (closed days are greyed out), then a free time of a vet ![Booking](docs/screenshots/booking.jpg) | **Pet details** with vaccination records ![Pet details](docs/screenshots/pet-details.jpg) |
| **Vet schedule:** the vet's own appointments with filters ![Vet schedule](docs/screenshots/vet-schedule.jpg) | **Admin overview:** pending requests, today's visits, this month's revenue and vaccines due soon ![Admin overview](docs/screenshots/admin-overview.jpg) |
| **Admin appointments:** approve or reject any appointment ![Admin appointments](docs/screenshots/admin-appointments.jpg) | **Edit veterinarian:** profile photo, specialties and services ![Edit veterinarian](docs/screenshots/admin-vet-edit.jpg) |
| **Access tokens** for the REST API and MCP ![Access tokens](docs/screenshots/access-tokens.jpg) | **Veterinarians:** each vet's specialties, services and working hours ![Veterinarians](docs/screenshots/admin-vets.jpg) |

## REST API

Base address: `https://localhost:<port>/api`. Responses are JSON and use DTOs, so private fields (owner ids, file paths, password hashes) are never sent.

**Logging in:** create a token on the **Access Tokens** page and send it in every request:

```
Authorization: Bearer vc_8f3c...
```

In the browser, the website's login cookie also works, so GET requests can be tried directly while logged in.

### Endpoints

| Method | Address | Who | Description |
|---|---|---|---|
| GET | `/api/services` | Everyone | Active services |
| GET | `/api/services/{id}` | Everyone | One service |
| GET | `/api/vets?serviceId=&specialtyId=` | Everyone | Vets, filtered by a service they offer and/or a specialty (LINQ) |
| GET | `/api/vets/available?serviceId=&date=` | Everyone | Free start times of every vet for a service on a day |
| GET | `/api/pets` | Member | The user's own pets |
| GET | `/api/pets/{id}` | Member | One of the user's pets |
| GET | `/api/pets/{id}/vaccinations` | Member | The pet's vaccinations with status (`Overdue`, `DueSoon`, `Upcoming`) |
| GET | `/api/appointments?status=&upcoming=` | Member | The user's appointments, filtered with LINQ |
| GET | `/api/appointments/{id}` | Member | One appointment with the examination note |
| POST | `/api/appointments` | Member | Book an appointment |
| POST | `/api/appointments/{id}/cancel` | Member | Cancel an appointment |
| GET | `/api/reports/services?from=&to=` | Admin | Appointment count and income per service (LINQ `GroupBy`) |

### Status Codes

| Code | When |
|---|---|
| **200 OK** | The request worked |
| **201 Created** | An appointment was booked. The `Location` header has its address |
| **204 No Content** | An appointment was cancelled |
| **400 Bad Request** | Missing or invalid input, or a booking rule failed (clash, closed hours, past date...) |
| **401 Unauthorized** | No token, or the token is wrong or deleted |
| **403 Forbidden** | Logged in, but the role is not allowed (e.g. a member asking for the admin report) |
| **404 Not Found** | It doesn't exist, or it belongs to another user |
| **429 Too Many Requests** | More than 100 requests in a minute |

### Examples

**Free times** · `GET /api/vets/available?serviceId=2&date=2026-12-18` → **200**

```json
{
  "serviceId": 2,
  "serviceName": "Vaccination",
  "durationMinutes": 15,
  "date": "2026-12-18",
  "vets": [
    {
      "veterinarianId": 1,
      "vetName": "Vet. Ayşe Yılmaz",
      "freeTimes": ["09:00", "09:15", "09:30", "09:45", "10:00", "..."]
    }
  ]
}
```

**Filter vets** · `GET /api/vets?serviceId=3` → **200**

```json
[
  {
    "id": 1,
    "name": "Vet. Ayşe Yılmaz",
    "bio": "10 years of experience in small animal medicine and surgery.",
    "specialties": ["Small Animals", "Surgery"],
    "services": ["General Examination", "Spaying and Neutering", "Vaccination"]
  }
]
```

**Vaccinations** · `GET /api/pets/1/vaccinations` → **200**

```json
{
  "petId": 1,
  "petName": "Pamuk",
  "vaccinations": [
    { "id": 1, "vaccineName": "Combination Vaccine", "dateGiven": "2026-01-09", "nextDoseDate": "2027-01-09", "status": "Upcoming", "notes": null },
    { "id": 2, "vaccineName": "Rabies Vaccine", "dateGiven": "2026-06-09", "nextDoseDate": "2027-06-09", "status": "Upcoming", "notes": null }
  ]
}
```

**Book** · `POST /api/appointments` → **201 Created**, `Location: /api/appointments/4`

```json
{
  "petId": 1,
  "veterinarianId": 1,
  "serviceId": 1,
  "startTime": "2026-12-18T10:00:00",
  "note": "Not eating well"
}
```

```json
{
  "id": 4,
  "petId": 1,
  "petName": "Pamuk",
  "veterinarianId": 1,
  "vetName": "Vet. Ayşe Yılmaz",
  "serviceId": 1,
  "serviceName": "General Examination",
  "startTime": "2026-12-18T10:00:00",
  "endTime": "2026-12-18T10:30:00",
  "durationMinutes": 30,
  "price": 750.0,
  "status": "Pending",
  "ownerNote": "Not eating well",
  "rejectionReason": null,
  "examinationNote": null
}
```

**Same time again** · `POST /api/appointments` → **400 Bad Request**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "The veterinarian already has an appointment at this time.",
  "status": 400
}
```

**Another user's pet, or a missing one** · `GET /api/pets/999` → **404 Not Found**

**Report** · `GET /api/reports/services?from=2026-12-01&to=2026-12-31` (admin) → **200**

```json
{
  "from": "2026-12-01",
  "to": "2026-12-31",
  "totalAppointments": 2,
  "totalRevenue": 500.0,
  "services": [
    { "serviceId": 1, "serviceName": "General Examination", "appointmentCount": 1, "completedCount": 0, "revenue": 0.0 },
    { "serviceId": 2, "serviceName": "Vaccination", "appointmentCount": 1, "completedCount": 1, "revenue": 500.0 }
  ]
}
```

How the report counts:

- `appointmentCount` includes **approved and completed** appointments. Pending, rejected, cancelled and expired ones are left out.
- `revenue` adds up the price of **completed** appointments only, because only those were actually done.
- In the example, the general examination is approved but not done yet, so it counts as 1 appointment with 0 revenue.

## MCP Server

The MCP server lets an AI assistant work with the clinic for the user. It runs inside the same web app at **`/mcp`** (Streamable HTTP) and uses the same service layer as the website, so the same rules apply.

- **Authorization:** only with an access token (`Authorization: Bearer vc_...`). Without one the answer is **401**.
- **Own data only:** the tools read the user from the token, so the assistant only sees that user's pets and appointments.

### Tools

| Tool | Parameters | Type | Description |
|---|---|---|---|
| `list_services` | – | Read | The clinic's services with ids, durations and prices |
| `my_pets` | – | Read | The user's pets |
| `available_times` | `serviceId`, `date` (yyyy-MM-dd) | Read | Free start times of every vet for a service on a day |
| `vaccine_schedule` | `petName` | Read | The pet's vaccinations and next due dates |
| `create_appointment` | `petName`, `serviceId`, `veterinarianId`, `startTime` (yyyy-MM-dd HH:mm), `note` | **Write** | Books an appointment (starts as Pending) |
| `my_appointments` | `onlyUpcoming` | Read | The user's appointments with status and examination notes |

If a rule fails (for example the time is taken, or there is no pet with that name), the tool returns the same clear message the website shows, and the assistant can try again.

### Connecting an AI Assistant

1. Log in as a member and create a token on the **Access Tokens** page.
2. Add the server to an MCP client. For example GitHub Copilot in VS Code reads `.mcp.json` in the project folder:

```json
{
  "mcpServers": {
    "vetclinic": {
      "type": "http",
      "url": "http://localhost:5099/mcp",
      "headers": { "Authorization": "Bearer ${VETCLINIC_TOKEN}" }
    }
  }
}
```

   The token is kept in the `VETCLINIC_TOKEN` environment variable, so it is never written into a file.
3. Ask, for example: *"When is Pamuk's next vaccine?"* or *"Book a general examination for Pamuk on Monday at 10:00."*

| | |
|---|---|
| **Read:** asked *"When is Pamuk's next vaccine?"*, the assistant calls `vaccine_schedule` and answers from the clinic's data ![MCP read tool](docs/screenshots/mcp-tools.jpg) | **Write:** asked in plain language to book a visit, the assistant chooses the tools itself: `list_services`, `my_pets` and `available_times` to find the service, the pet and a free time, then `create_appointment` creates the appointment (Pending) ![MCP write tool](docs/screenshots/mcp-write.jpg) |

## Security

- Passwords and logins are handled by ASP.NET Core Identity. Pages and API endpoints check roles with `[Authorize]`.
- Owner checks are done in the service layer, so they can't be skipped from any page, API call or MCP tool.
- Access tokens are 32 random bytes. Only their SHA-256 hash is stored, so a copy of the database doesn't contain working tokens. Deleting a token blocks it immediately, and tokens of a locked account stop working.
- Rate limiting: at most 10 login or register attempts per minute per IP address, and 100 API/MCP requests per minute per token.
- Forms use anti-forgery tokens. EF Core sends all values as SQL parameters.
- Pet photos are checked (JPG/PNG only, max 2 MB, and the file's first bytes must really be a JPG or PNG) and are only shown to their owner.
- Vet profile photos get the same checks. They are saved with a random file name, because the uploaded name can't be trusted.

## Photo Credits

- Pet and service photos: [Unsplash](https://unsplash.com) (free to use under the Unsplash License).
- Sample photo of Pamuk (`Data/SeedPhotos/pamuk.jpg`): Amy Chen on Unsplash.
- Veterinarian portraits: AI-generated images (Google Gemini); they don't show real people.
