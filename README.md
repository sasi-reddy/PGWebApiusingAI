# PGWebApi

A professional ASP.NET Core Web API project demonstrating REST API best practices.

## Description

This is a production-ready ASP.NET Core Web API application that provides weather forecast endpoints. It includes Swagger/OpenAPI documentation and follows ASP.NET Core conventions.

## Project Structure

```
PGWebApi/
├── Controllers/
│   └── WeatherForecastController.cs    # API controller with GET endpoint
├── Properties/
│   └── launchSettings.json             # Application launch configurations
├── WeatherForecast.cs                  # Data model
├── Program.cs                          # Application entry point
├── appsettings.json                    # Configuration settings
├── appsettings.Development.json        # Development-specific settings
└── PGWebApi.csproj                     # Project configuration
```

## Configuration

The project uses the following configuration:

- **Framework:** ASP.NET Core Web API targeting .NET 8.0
- **SDK:** `Microsoft.NET.Sdk.Web`
- **Nullable:** Enabled (strict null checking)
- **Implicit Usings:** Enabled
- **API Documentation:** Swagger/Swashbuckle integrated
- **HTTPS:** Configured for development and production

### NuGet Packages

- `Microsoft.AspNetCore.OpenApi` (v8.0.0) - OpenAPI support
- `Swashbuckle.AspNetCore` (v6.4.0) - Swagger UI and generation

## Prerequisites

- [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) or later

## Building the Project

```bash
dotnet build
```

## Running the Application

### Development Mode (HTTP)
```bash
dotnet run --launch-profile http
```

### HTTPS Mode
```bash
dotnet run --launch-profile https
```

The application will start and automatically open Swagger UI:
- HTTP: `http://localhost:5000/swagger`
- HTTPS: `https://localhost:7000/swagger`

## API Endpoints

### Get Weather Forecast

**Endpoint:** `GET /weatherforecast`

**Description:** Returns a 5-day weather forecast

**Response Example:**
```json
[
  {
    "date": "2026-03-20",
    "temperatureC": 25,
    "temperatureF": 77,
    "summary": "Warm"
  },
  {
    "date": "2026-03-21",
    "temperatureC": -5,
    "temperatureF": 23,
    "summary": "Freezing"
  }
]
```

## Features

- ✅ RESTful API design
- ✅ Swagger/OpenAPI documentation
- ✅ Dependency injection configured
- ✅ Logging configured
- ✅ HTTPS support
- ✅ Development/Production environment separation
- ✅ Nullable reference types enabled

## Development

The project includes:
- **Controllers:** API endpoints and routing
- **Models:** Data transfer objects
- **Services:** Business logic (extensible)
- **Configuration:** Environment-specific settings

## Additional Notes

- Swagger UI is automatically available in Development mode at `/swagger`
- All endpoints are fully documented in Swagger
- The application uses dependency injection for the logger
- CORS can be added as needed for cross-origin requests
