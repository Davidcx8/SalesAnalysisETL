<p align="center">
  <img src="https://img.shields.io/badge/.NET-8.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" alt=".NET 8">
  <img src="https://img.shields.io/badge/C%23-239120?style=for-the-badge&logo=csharp&logoColor=white" alt="C#">
  <img src="https://img.shields.io/badge/SQL_Server-CC2927?style=for-the-badge&logo=microsoftsqlserver&logoColor=white" alt="SQL Server">
  <img src="https://img.shields.io/badge/License-MIT-blue?style=for-the-badge" alt="License">
</p>

<h1 align="center">SalesAnalysisETL</h1>

<p align="center">
  <strong>Automated ETL pipeline for multi-source sales data aggregation into a dimensional Data Warehouse</strong>
</p>

<p align="center">
  <a href="#-architecture">Architecture</a> &bull;
  <a href="#-tech-stack">Tech Stack</a> &bull;
  <a href="#-getting-started">Getting Started</a> &bull;
  <a href="#-configuration">Configuration</a> &bull;
  <a href="#-project-structure">Structure</a>
</p>

---

## Overview

SalesAnalysisETL is a background worker service that automatically extracts sales data from multiple heterogeneous sources, transforms it into a normalized star schema, and loads it into a SQL Server Data Warehouse on a configurable schedule.

The system consolidates data from **CSV files**, a **REST API**, and a **relational database** into a unified analytical model optimized for reporting and BI dashboards.

## Architecture

The solution follows **Clean Architecture** principles with clear separation of concerns across four layers:

```
┌─────────────────────────────────────────────────────────┐
│                   Presentation Layer                     │
│  ┌─────────────────────┐  ┌───────────────────────────┐ │
│  │   WorkerServiceDW   │  │           API             │ │
│  │  (Background ETL)   │  │  (Data Source Provider)   │ │
│  └──────────┬──────────┘  └───────────────────────────┘ │
├─────────────┼───────────────────────────────────────────┤
│              │         Application Layer                 │
│  ┌──────────▼──────────────────────────────────────┐    │
│  │  EtlOrchestrationService                        │    │
│  │  ├── ExtractionService                          │    │
│  │  ├── TransformationService                      │    │
│  │  └── LoadService                                │    │
│  └──────────┬──────────────────────────────────────┘    │
├─────────────┼───────────────────────────────────────────┤
│              │         Domain Layer                      │
│  ┌──────────▼──────────────────────────────────────┐    │
│  │  Entities: CSV, API, DB, DW (Dimensions+Facts)  │    │
│  └──────────┬──────────────────────────────────────┘    │
├─────────────┼───────────────────────────────────────────┤
│              │       Persistence Layer                   │
│  ┌──────────▼──────────────────────────────────────┐    │
│  │  CsvSourceRepository   (File System)            │    │
│  │  ApiSourceRepository   (REST API via HTTP)      │    │
│  │  DbSourceRepository    (SQL Server - Source DB) │    │
│  │  DwRepository          (SQL Server - Data WH)   │    │
│  └─────────────────────────────────────────────────┘    │
└─────────────────────────────────────────────────────────┘
```

### ETL Pipeline Flow

```
   EXTRACT                     TRANSFORM                      LOAD
 ┌──────────┐              ┌──────────────┐             ┌──────────────┐
 │ orders.csv│──┐          │  Normalize   │             │  DIM_Date    │
 └──────────┘  │          │  Deduplicate │             │  DIM_Customer│
 ┌──────────┐  ├────────► │  Build Keys  │ ──────────► │  DIM_Product │
 │details.csv│─┤          │  Star Schema │             │  DIM_Status  │
 └──────────┘  │          │  Mapping     │             │  FACT_Sales  │
 ┌──────────┐  │          └──────────────┘             └──────────────┘
 │ API /api │──┤
 │/customers│  │
 │/products │──┘
 ┌──────────┐  │
 │ SQL DB   │──┘
 │ (Historic│
 └──────────┘
```

### Data Warehouse Schema (Star Schema)

```
                        ┌──────────────┐
                        │   DIM_Date   │
                        │──────────────│
                        │ DateKey (PK) │
                        │ FullDate     │
                        │ Year         │
                        │ Quarter      │
                        │ Month        │
                        │ ...          │
                        └──────┬───────┘
                               │
┌──────────────┐     ┌─────────▼──────────┐     ┌──────────────┐
│ DIM_Customer │────►│    FACT_Sales      │◄────│ DIM_Product  │
│──────────────│     │────────────────────│     │──────────────│
│ CustomerKey  │     │ DateKey (FK)       │     │ ProductKey   │
│ CustomerID   │     │ CustomerKey (FK)   │     │ ProductID    │
│ FullName     │     │ ProductKey (FK)    │     │ ProductName  │
│ Email        │     │ StatusKey (FK)     │     │ CategoryName │
│ City         │     │ OrderID            │     │ Price        │
│ Country      │     │ Quantity           │     └──────────────┘
└──────────────┘     │ UnitPrice          │
                     │ TotalPrice         │     ┌──────────────┐
                     │ Discount           │◄────│DIM_OrderStatus│
                     └────────────────────┘     │──────────────│
                                                │ StatusKey    │
                                                │ StatusName   │
                                                └──────────────┘
```

## Tech Stack

| Component | Technology |
|-----------|------------|
| Runtime | .NET 8.0 |
| Language | C# 12 (Nullable, Records) |
| Background Service | `Microsoft.Extensions.Hosting` Worker |
| Data Access | ADO.NET + `SqlBulkCopy` |
| HTTP Client | `IHttpClientFactory` + System.Net.Http.Json |
| Database | SQL Server (Source DB + Data Warehouse) |
| API | ASP.NET Core 8 Web API (Swagger) |
| DI | `Microsoft.Extensions.DependencyInjection` |
| Config | `IOptions<T>` Pattern + `appsettings.json` |

## Getting Started

### Prerequisites

- [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [SQL Server](https://www.microsoft.com/en-us/sql-server) (Express, Developer, or full edition)
- An existing **SalesAnalysisSystemDB** (source database)
- An empty **SalesAnalysisSystemDW** (data warehouse - run the provided SQL scripts)

### Installation

```bash
# Clone the repository
git clone https://github.com/Davidcx8/SalesAnalysisETL.git
cd SalesAnalysisETL

# Restore dependencies
dotnet restore

# Build the solution
dotnet build --configuration Release
```

### Configuration

1. Copy `appsettings.json` to `appsettings.Development.json`:

```bash
cp SalesAnalysisETL.WorkerServiceDW/appsettings.json \
   SalesAnalysisETL.WorkerServiceDW/appsettings.Development.json
```

2. Edit `appsettings.Development.json` with your local settings:

```json
{
  "Worker": {
    "RunIntervalSeconds": 300
  },
  "ExtractionSources": {
    "OrdersCsvPath": "C:\\path\\to\\orders.csv",
    "OrderDetailsCsvPath": "C:\\path\\to\\order_details.csv",
    "ApiBaseUrl": "https://localhost:7134/"
  },
  "ConnectionStrings": {
    "SalesAnalysisSystemDB": "Server=YOUR_SERVER;Database=SalesAnalysisSystemDB;Trusted_Connection=True;TrustServerCertificate=True",
    "SalesAnalysisSystemDW": "Server=YOUR_SERVER;Database=SalesAnalysisSystemDW;Trusted_Connection=True;TrustServerCertificate=True"
  }
}
```

3. Initialize the Data Warehouse using the provided SQL scripts:
   - `SalesAnalysisSystemDWScript.sql` - Creates the DW schema (dimensions + facts)
   - `SalesAnalysisSystemDBScript.sql` - Creates the source database

### Running

```bash
# Run the ETL Worker Service
dotnet run --project SalesAnalysisETL.WorkerServiceDW

# Run the API (data source for customers/products)
dotnet run --project SalesAnalysisETL.API
```

The worker will execute the ETL pipeline immediately and then repeat every **300 seconds** (configurable via `Worker:RunIntervalSeconds`).

## Project Structure

```
SalesAnalysisETL/
├── SalesAnalysisETL.Domain/                 # Domain layer - pure entities
│   └── Entities/
│       ├── API/                             # API response models
│       ├── CSV/                             # CSV row records
│       ├── DB/                              # Source DB entities
│       └── DW/                              # Data Warehouse entities
│           ├── Dimensions/                  # Dim tables (Date, Customer, Product, Status)
│           └── Facts/                       # Fact tables (Sales)
│
├── SalesAnalysisETL.Application/            # Application layer - business logic
│   ├── DTOs/
│   │   ├── Extraction/                      # ExtractionSnapshotDto, Options
│   │   └── Transformation/                  # TransformedSnapshotDto
│   ├── Interfaces/                          # Service contracts
│   ├── Repositories/                        # Repository contracts
│   └── Services/                            # ETL orchestration + Extract/Transform/Load
│
├── SalesAnalysisETL.Persistence/            # Infrastructure layer - data access
│   └── Repositories/
│       ├── API/                             # REST API client (customers, products)
│       ├── CSV/                             # CSV file parser (orders, details)
│       ├── DB/                              # SQL Server source reader
│       └── DW/                              # SQL Server DW loader (SqlBulkCopy)
│
├── SalesAnalysisETL.WorkerServiceDW/        # Background worker (presentation)
│   ├── Program.cs                           # Host builder + DI setup
│   ├── Worker.cs                            # BackgroundService implementation
│   ├── WorkerOptions.cs                     # Interval configuration
│   └── appsettings*.json                    # Configuration files
│
└── SalesAnalysisETL.API/                    # REST API (data source)
    ├── Controllers/                         # Customers, Products endpoints
    └── Data/                                # API's own data layer
```

## Key Design Decisions

- **Full Refresh Strategy**: The DW is cleared and rebuilt on each ETL cycle, ensuring data consistency at the cost of simplicity
- **Bulk Operations**: Uses `SqlBulkCopy` for high-performance inserts into the Data Warehouse
- **Surrogate Keys**: The DW uses auto-increment surrogate keys (`CustomerKey`, `ProductKey`, `StatusKey`) while preserving natural keys for traceability
- **Transaction Safety**: The load phase runs inside a SQL transaction with automatic rollback on failure
- **Parallel Extraction**: Source data is extracted concurrently from all sources using `Task.WhenAll`
- **Date Dimension**: Automatically generates a complete date dimension from the fact data, including fiscal attributes (quarter, week, weekend flag)

## License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.
