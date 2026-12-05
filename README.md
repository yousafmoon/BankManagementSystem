# Bank Management System

A full-stack Bank Management System built with **ASP.NET Core Web API, React, TypeScript, and SQL Server**. The application provides role-based banking operations for administrators and customers.

## Project Overview

The system provides separate workspaces for administrators and customers, with secure authentication and banking transaction management.

### Admin Features

- Admin login and role-based access
- Dashboard with customer, account, deposit, and withdrawal statistics
- Customer management (create, view, update, and delete)
- Recent transaction monitoring

### Customer Features

- Secure customer login
- Customer dashboard
- View bank accounts and account details
- Deposit and withdraw funds
- Transfer funds to saved beneficiaries
- Transaction history
- Beneficiary management
- View customer profile

## Technologies Used

### Backend

- C#
- ASP.NET Core Web API (.NET 10)
- Entity Framework Core
- SQL Server
- ASP.NET Core Identity
- JWT Authentication
- Dependency Injection
- Data Transfer Objects (DTOs)

### Frontend

- React
- TypeScript
- Vite
- Tailwind CSS
- Axios
- React Router DOM

### Testing and Tools

- xUnit
- Entity Framework Core InMemory
- Visual Studio
- Visual Studio Code
- Git and GitHub

## Project Structure

```text
BankManagementSystem/
│
├── BankManagementAPI/
│   ├── Controllers/
│   ├── Data/
│   ├── DTOs/
│   ├── Models/
│   ├── Services/
│   ├── Migrations/
│   └── Program.cs
│
├── BankManagementAPI.Tests/
│
├── BankManagementUI/
│   ├── src/
│   ├── public/
│   └── package.json
│
├── BankManagementAPI.slnx
├── .gitignore
└── README.md
```

## Getting Started

### Prerequisites

Install the following:

- .NET 10 SDK
- SQL Server or SQL Server LocalDB
- Node.js and npm
- Visual Studio or Visual Studio Code

### 1. Clone the Repository

```bash
git clone https://github.com/yousafmoon/BankManagementSystem.git
cd BankManagementSystem
```

### 2. Configure the Backend

Open the solution in Visual Studio.

Configure the database connection string in your local configuration.

Set sensitive configuration values using .NET User Secrets, including:

- `Jwt:Key`
- `Admin:Email`
- `Admin:Password`
- `Admin:FullName`

Configure SMTP settings through User Secrets if email functionality is required.

### 3. Apply Database Migrations

From the solution root, run:

```bash
dotnet ef database update --project BankManagementAPI
```

If the EF Core command-line tool is not installed:

```bash
dotnet tool install --global dotnet-ef
```

### 4. Run the Backend

From the solution root:

```bash
dotnet run --project BankManagementAPI
```

The local API endpoints are:

```text
HTTP:  http://localhost:5234
HTTPS: https://localhost:7214
```

### 5. Configure and Run the Frontend

Open a terminal in the frontend folder:

```bash
cd BankManagementUI
npm install
```

Create a local `.env` file:

```env
VITE_API_BASE_URL=http://localhost:5234/api
```

Start the frontend:

```bash
npm run dev
```

Open:

```text
http://localhost:5173
```

## Run Unit Tests

From the solution root:

```bash
dotnet test
```

## Security

- JWT-based authentication
- Role-based authorization for Admin and Customer
- Sensitive configuration managed outside committed source files
- Backend authorization protects restricted API operations

## Project Status

The core backend and frontend workflows have been implemented. Further improvements, deployment, and cloud integration are planned.

## Author

**Muhammad Yousaf Kayani**

GitHub: https://github.com/yousafmoon

LinkedIn: https://www.linkedin.com/in/yousaf-kayani-a2963729/
