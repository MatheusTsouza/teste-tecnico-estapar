# Estapar Parking Lot API

Sistema backend para gerenciamento de estacionamento — controle de vagas, entrada/saída de veículos e cálculo de receita com preço dinâmico.

## Stack

- **Runtime**: .NET 8 (LTS)
- **Framework**: ASP.NET Core WebAPI
- **ORM**: Entity Framework Core 8
- **Banco de Dados**: SQL Server
- **Documentação**: Swagger/OpenAPI
- **Containerização**: Docker + Docker Compose

## Pré-requisitos

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (para SQL Server)
- Git

## Como Executar

### 1. Subir o SQL Server via Docker

```bash
docker-compose up -d sqlserver
```

### 2. Aplicar Migrations

```bash
cd src/Estapar.ParkingLot
dotnet ef database update
```

### 3. Executar a API

```bash
dotnet run --project src/Estapar.ParkingLot
```

### 4. Acessar Swagger

```
http://localhost:5000/swagger
```

## Arquitetura

**Service Layer Pattern** com projeto único e separação por responsabilidade:

```
src/Estapar.ParkingLot/
├── Controllers/     → Thin controllers (HTTP concerns)
├── Services/        → Business logic (Service Layer)
├── Models/
│   ├── Entities/    → EF Core entities
│   └── DTOs/        → Request/Response objects
├── Data/            → DbContext + Configurations
├── Middleware/       → Cross-cutting concerns
└── Program.cs       → Composition Root
```

## Endpoints

| Método | Rota | Descrição |
|--------|------|-----------|
| POST | `/webhook` | Recebe eventos ENTRY, PARKED, EXIT |
| GET | `/revenue` | Retorna receita por setor e data |

## Regras de Negócio

- **Preço dinâmico**: Calculado na entrada, baseado na lotação atual
- **30 minutos grátis**: Primeiros 30 min de estacionamento não são cobrados
- **Bloqueio de entrada**: Quando lotação = 100%, novas entradas são bloqueadas
- **Arredondamento**: Tempo cobrado é arredondado para cima (hora cheia)
