# Tasks API

![CI](https://github.com/yuhancano33-blip/tasks-api/actions/workflows/ci.yml/badge.svg)

A REST API for managing personal tasks, built with **ASP.NET Core 8**, **Entity Framework Core** and **JWT authentication**. Each user registers, logs in and manages only their own tasks.

I built it as a portfolio project to show how I structure a backend in .NET: layered architecture, DTOs, validation, authentication, integration tests, Docker and continuous integration.

## Tech stack

- C# / .NET 8, ASP.NET Core Web API (controllers)
- Entity Framework Core 8 with SQLite
- JWT Bearer authentication, passwords hashed with ASP.NET Core Identity's `PasswordHasher`
- Swagger / OpenAPI with JWT support
- xUnit + `WebApplicationFactory` integration tests (in-memory SQLite)
- Docker and Docker Compose
- GitHub Actions (build, tests and Docker image on every push)

## Features

- Register and log in, receiving a signed JWT
- Create, read, update and delete tasks
- Task states: `Pending`, `InProgress`, `Done`, plus optional due date
- Filter by state and paginate results (`?state=Pending&page=1&pageSize=10`)
- Users can only see and change their own tasks
- Input validation with clear `400` responses and RFC 7807 problem details
- Health check at `/health`

## Project structure

```
src/TasksApi
├── Controllers/   HTTP endpoints (Auth, Tasks)
├── Domain/        Entities (User, TaskItem, TaskState)
├── Dtos/          Request and response contracts
├── Data/          EF Core DbContext and model configuration
├── Services/      Business logic (auth, tokens, tasks)
└── Program.cs     Dependency injection, JWT, Swagger, middleware
tests/TasksApi.Tests
└── Integration tests that run the real API against an in-memory database
```

## Run it

### With .NET 8

```bash
cd src/TasksApi
dotnet run
```

Open `http://localhost:5275/swagger`. In Development the app uses a local SQLite file and a development JWT key.

### With Docker

```bash
docker compose up --build
```

Open `http://localhost:8080/swagger`. Change `Jwt__Key` in `docker-compose.yml` before using it anywhere other than your machine.

### Run the tests

```bash
dotnet test
```

## Try it

1. `POST /api/auth/register` with `{ "email": "me@example.com", "password": "Password123!" }`
2. Copy the `token` from the response and click **Authorize** in Swagger
3. `POST /api/tasks` with `{ "title": "My first task", "dueDate": "2027-01-15" }`
4. `GET /api/tasks?state=Pending`
5. `PUT /api/tasks/{id}` with `"state": "Done"`

## Endpoints

| Method | Route | Auth | Description |
|---|---|---|---|
| POST | `/api/auth/register` | No | Create an account and get a token |
| POST | `/api/auth/login` | No | Log in and get a token |
| GET | `/api/tasks` | Yes | List your tasks (filter + pagination) |
| GET | `/api/tasks/{id}` | Yes | Get one task |
| POST | `/api/tasks` | Yes | Create a task |
| PUT | `/api/tasks/{id}` | Yes | Update a task |
| DELETE | `/api/tasks/{id}` | Yes | Delete a task |
| GET | `/health` | No | Health check |

## Author

**Yorlan Marroquín Cano** · .NET Developer · Medellín, Colombia
[LinkedIn](https://www.linkedin.com/in/yorlan-cano) · [GitHub](https://github.com/yuhancano33-blip)
