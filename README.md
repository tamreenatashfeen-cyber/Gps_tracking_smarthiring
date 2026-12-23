# 📍 Smart Attendance & GPS Field Workforce Tracking System

A complete enterprise attendance, live GPS tracking, selfie verification, and automated payroll management solution built for field employees. The system connects a **Native Android Mobile App** with an **ASP.NET Core REST API**, an **ASP.NET Core MVC Web Portal (Admin & HR)**, and a **Microsoft SQL Server** database.

---

## ✨ Key Features

### 📱 Android Field Employee App (Kotlin)
- **Secure Role-Based Login:** Employees sign in using company-issued Employee ID and password (no public sign-up).
- **Photo + GPS Attendance (`Login` & `Logout`):** Captures a live camera selfie along with exact GPS coordinates to mark shift start and end.
- **Automated 5-Minute Background GPS Tracking:** Continuously logs employee location every 5 minutes during an active shift using a Foreground Service and AlarmManager.
- **GPS Status Detection:** Detects whether device Location/GPS is `ON` or `OFF` and logs alerts accordingly.
- **Offline Queue & Auto-Sync:** Stores attendance photos and GPS logs locally in SQLite when offline and syncs automatically via WorkManager once internet connectivity returns.

### 🖥️ Admin & HR Web Portal (ASP.NET Core MVC)
- **Role-Based Access Control (`ADMIN` vs `HR`):** Dedicated portal login toggle with strict server-side authorization.
- **Employee Management (`Admin Only`):** Register new field employees with CNIC, designation, monthly salary, and mobile app credentials.
- **Live GPS Trail & Google Maps Pin (`Admin Only`):** View 5-minute GPS coordinate logs by Employee ID and Date with direct **Open in Map** pins.
- **Captured Selfie Verification (`Admin` & `HR`):** Inspect timestamped Login and Logout photos paired with GPS coordinates.
- **Monthly Attendance Sheet (`Admin` & `HR`):** Day-by-day `Present` and `Absent` status breakdown with clock-in and clock-out timestamps.
- **Automated Payroll Calculator (`Admin` & `HR`):** Computes payable monthly salary automatically based on distinct present days:
  \[\text{Calculated Salary} = \left(\frac{\text{Monthly Salary}}{\text{Total Days in Month}}\right) \times \text{Distinct Present Days}\]

---

## 🛠️ Tech Stack

| Layer | Technology |
| :--- | :--- |
| **Mobile App** | Android (Kotlin), CameraX, Google Play Services Location, Retrofit, WorkManager, SQLite |
| **Backend API** | C#, ASP.NET Core 8 Web API, Entity Framework Core, JWT Authentication, BCrypt |
| **Web Portal** | ASP.NET Core 8 MVC, Razor Views, Bootstrap 5, Session-Based RBAC |
| **Database** | Microsoft SQL Server (SSMS) |

---

## 📂 Repository Structure

```text
Gps_tracking_smarthiring/
├── Api/            # ASP.NET Core REST API, JWT Auth, Controllers & EF Core Models
├── Web/            # Admin & HR Web Portal (MVC Controllers, Views & UI)
├── Android/        # Native Kotlin Android App (CameraX, GPS Service & Offline Sync)
├── SQLQuery1.sql   # SQL Server Database Schema & Initial Seed Script
└── .gitignore      # Excludes build artifacts and private captured photos
```

---

## 🚀 Getting Started (Local Setup)

### 1. Database Setup (SQL Server)
1. Open **SQL Server Management Studio (SSMS)**.
2. Open and execute `SQLQuery1.sql` to create `SmartAttendanceDb` along with all tables and seed accounts.

### 2. Run the Backend API
```bash
cd Api
dotnet run
```
*The API starts listening on `http://0.0.0` (Swagger UI available at `/swagger`).*

### 3. Run the Admin & HR Web Portal
```bash
cd Web
dotnet run
```
*Open your browser and navigate to `http://localhost:5250`.*

### 4. Run the Android App
1. Open the `Android/` folder in **Android Studio**.
2. Connect an Android device via USB (with USB Debugging enabled) and run:
   ```bash
   adb reverse tcp:5197 tcp:5197
   ```
3. Click **Run (`▶`)** in Android Studio to install and launch the app.

---

## 🔐 Demo Credentials

| Role | Portal | Username / ID | Password |
| :--- | :--- | :--- | :--- |
| **System Admin** | Web Portal (`Admin Tab`) | `admin01` | `Admin@123` |
| **HR Manager** | Web Portal (`HR Tab`) | `hr01` | `Hr@123` |
| **Field Employee** | Android Mobile App | `EMP-1001` | *(Created via Admin Portal)* |

---

## 📄 License
This project was developed as an enterprise workforce tracking and attendance management system.
