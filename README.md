# ATM API — Desafío técnico Metafar

API REST en .NET 8 que simula las operaciones de un cajero automático: autenticación con tarjeta y PIN, consulta de saldo, extracción de dinero e historial de operaciones paginado.

---

## Diagrama de entidades (DER)

```mermaid
erDiagram
    USER {
        int Id PK
        string Name
    }
    ACCOUNT {
        int Id PK
        long AccountNumber UK
        decimal Balance "decimal(18,2)"
        datetime LastWithdrawalDate "nullable, UTC"
        binary RowVersion "concurrencia optimista"
        int UserId FK
    }
    CARD {
        int Id PK
        string CardNumber UK
        string PinHash "BCrypt"
        bool IsBlocked
        int FailedAttempts
        int AccountId FK
    }
    TRANSACTION {
        int Id PK
        decimal Amount "decimal(18,2)"
        int Type "enum: Withdrawal"
        datetime Timestamp "UTC"
        int AccountId FK
        int CardId FK "nullable"
    }

    USER ||--o{ ACCOUNT : "posee"
    ACCOUNT ||--o{ CARD : "tiene"
    ACCOUNT ||--o{ TRANSACTION : "registra"
    CARD ||--o{ TRANSACTION : "realiza"
```

---

## Levantar con Docker

```bash
# 1. Clonar y posicionarse en la raíz del repositorio
git clone <repo-url>
cd metafar-challenge

# 2. Crear .env con credenciales
cp .env.example .env
# Editar .env: completar DB_PASSWORD y JWT_SECRET

# 3. Construir y levantar los tres servicios
docker compose up --build
```

Una vez levantado:

| Servicio | URL |
|---|---|
| Swagger UI | http://localhost:5000/swagger |
| Health check | http://localhost:5000/health |
| Seq (logs) | http://localhost:5341 |

> El primer arranque puede tardar ~90 s mientras SQL Server 2022 inicializa y se aplican las migraciones.

### Servicios en `docker-compose.yml`

| Servicio | Imagen | Puerto |
|---|---|---|
| `db` | `mcr.microsoft.com/mssql/server:2022-latest` | 1433 |
| `api` | Build desde `Dockerfile` | 5000 |
| `seq` | `datalust/seq:latest` | 5341 |

- **Volumen `sqlserver_data`** — persistencia de datos de SQL Server entre reinicios del contenedor.
- **Variables sensibles** (`DB_PASSWORD`, `JWT_SECRET`) en `.env` (nunca commiteado). Se incluye `.env.example` como referencia.
- **Migraciones** — se aplican desde el `entrypoint.sh` usando un `efbundle` compilado en la imagen. Nunca se llama `Migrate()` o `EnsureCreated()` en startup.

---

## Configuración de bases de datos

El proyecto usa **tres bases de datos separadas** según el entorno:

| Base de datos | Entorno | Connection string |
|---|---|---|
| `AtmApi` | Docker (`docker compose`) | `appsettings.json` (`Server=db,1433`) |
| `AtmApi_Dev` | Desarrollo local (`dotnet run`) | `appsettings.Development.json` (`Server=localhost,1433`) |
| `AtmApi_Integration` | Tests de integración | `appsettings.Integration.json` (`Server=localhost,1433`) |

### Desarrollo local

```bash
cd atm-api

# 1. Aplicar migraciones + seed data
dotnet ef database update \
  --project src/AtmApi.Infrastructure \
  --startup-project src/AtmApi.Api

# 2. Ejecutar la API
dotnet run --project src/AtmApi.Api
```

### Tests de integración

```bash
cd atm-api

# 1. Crear la base de datos (una sola vez)
docker exec -it <container-sqlserver> /opt/mssql-tools18/bin/sqlcmd \
  -S localhost -U sa -P 'YourStrong@Passw0rd' -C \
  -Q "CREATE DATABASE AtmApi_Integration"

# 2. Aplicar migraciones
dotnet ef database update \
  --project src/AtmApi.Infrastructure \
  --startup-project src/AtmApi.Api \
  -- --environment Integration

# 3. Ejecutar tests
dotnet test -c Release --filter "Category=Integration.Api"
```

> Los tests usan [Respawn](https://github.com/jbogard/Respawn) para limpiar las tablas entre cada test y re-insertan los datos semilla automáticamente.

---

## Credenciales de prueba (seed data)

| Tarjeta | PIN | Estado | Cuenta | Saldo inicial |
|---|---|---|---|---|
| `4111111111111111` | `1234` | Activa | 1000000001 | $5 000,00 |
| `5500005555555559` | — | Bloqueada | 1000000002 | $2 500,00 |

Ambas cuentas tienen 15 transacciones históricas cada una para probar la paginación.

---

## Endpoints

### POST /auth/login

Autentica con número de tarjeta y PIN. Retorna JWT.

**Request**
```bash
curl -s -X POST http://localhost:5000/auth/login \
  -H "Content-Type: application/json" \
  -d '{"cardNumber":"4111111111111111","pin":"1234"}'
```

**Response 200**
```json
{
  "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9..."
}
```

**Errores posibles**

| Código HTTP | errorCode | Motivo |
|---|---|---|
| 404 | `Atm.CardNotFound` | Tarjeta no existe |
| 403 | `Atm.CardBlocked` | Tarjeta bloqueada |
| 401 | `Atm.InvalidPin` | PIN incorrecto (incrementa contador; al 4.° intento bloquea) |

```json
{ "errorCode": "Atm.InvalidPin", "message": "PIN incorrecto." }
```

---

### GET /account/balance

Devuelve saldo, nombre del titular y fecha del último retiro.
Requiere JWT en header `Authorization: Bearer <token>`.

**Request**
```bash
TOKEN="eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9..."

curl -s http://localhost:5000/account/balance \
  -H "Authorization: Bearer $TOKEN"
```

**Response 200**
```json
{
  "userName": "Pablo Mendez",
  "accountNumber": 1000000001,
  "balance": 5000.00,
  "lastWithdrawalDate": null
}
```

---

### POST /account/withdraw

Extrae un monto de la cuenta asociada al JWT.
Requiere JWT. Usa transacción Serializable + concurrencia optimista (`rowversion`).

**Request**
```bash
curl -s -X POST http://localhost:5000/account/withdraw \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{"amount": 500.00}'
```

**Response 200**
```json
{
  "accountNumber": 1000000001,
  "amount": 500.00,
  "newBalance": 4500.00,
  "timestamp": "2026-02-28T18:00:00Z"
}
```

**Errores posibles**

| Código HTTP | errorCode | Motivo |
|---|---|---|
| 400 | `Atm.InvalidAmount` | Monto ≤ 0 |
| 400 | `Atm.InsufficientFunds` | Saldo insuficiente |
| 404 | `Atm.CardNotFound` | Tarjeta no encontrada |
| 404 | `Atm.AccountNotFound` | Cuenta no encontrada |
| 409 | `Atm.ConcurrencyConflict` | Conflicto de concurrencia |

---

### GET /account/operations

Historial paginado de transacciones. Requiere JWT.

**Query params**

| Parámetro | Tipo | Default | Máx | Descripción |
|---|---|---|---|---|
| `page` | int | 1 | — | Número de página (base 1) |
| `pageSize` | int | 10 | 100 | Ítems por página |
| `cardNumber` | string | — | — | Filtrar por tarjeta específica |

**Request — todas las operaciones, página 1**
```bash
curl -s "http://localhost:5000/account/operations?page=1&pageSize=5" \
  -H "Authorization: Bearer $TOKEN"
```

**Response 200**
```json
{
  "data": [
    { "amount": 750.00, "type": "Withdrawal", "timestamp": "2026-01-16T10:00:00Z" },
    { "amount": 700.00, "type": "Withdrawal", "timestamp": "2026-01-15T10:00:00Z" },
    { "amount": 650.00, "type": "Withdrawal", "timestamp": "2026-01-14T10:00:00Z" }
  ],
  "page": 1,
  "pageSize": 5,
  "totalCount": 15,
  "hasNext": true
}
```

**Filtrar por tarjeta**
```bash
curl -s "http://localhost:5000/account/operations?cardNumber=4111111111111111" \
  -H "Authorization: Bearer $TOKEN"
```

---

## Arquitectura

**Clean Architecture** — cuatro proyectos con dependencias unidireccionales:

```
AtmApi.Api → AtmApi.Application → AtmApi.Domain
AtmApi.Infrastructure → AtmApi.Application + AtmApi.Domain
```

### Justificación frente a alternativas

| Alternativa | Por qué no |
|---|---|
| **Hexagonal (Ports & Adapters)** | Mismos principios pero con terminología menos estandarizada en .NET (ports/adapters). Clean Architecture tiene convenciones más difundidas y mayor adopción en el ecosistema. |
| **Onion** | Agrega anillos de abstracción que en proyectos de tamaño medio no aportan diferenciación real respecto a Clean Architecture. |

### Feature folders

Minimal APIs — sin MVC controllers. Cada sub-feature es una carpeta con archivos separados por responsabilidad:

```
src/AtmApi.Api/Features/
  Auth/Login/         → LoginEndpoint, LoginCommand, LoginHandler, LoginResponse
  Account/Balance/    → BalanceEndpoint, BalanceQuery, BalanceHandler, BalanceResponse
  Account/Withdraw/   → WithdrawEndpoint, WithdrawCommand, WithdrawHandler, WithdrawResponse
  Account/Operations/ → OperationsEndpoint, OperationsQuery, OperationsHandler, OperationsResponse
```

---

## Decisiones de diseño

### Modelo de datos

| Decisión | Motivo | Trade-off |
|---|---|---|
| `User 1:N Account` | Un usuario puede tener múltiples cuentas (corriente, caja de ahorro). | Agrega un JOIN extra en queries respecto a un 1:1, pero refleja la realidad del dominio bancario. |
| `Account 1:N Card` | Una cuenta puede tener tarjeta titular y tarjetas adicionales. | El FK `Card.AccountId` es directo y simple; una tabla de junction sería innecesaria para semántica 1:N. |
| `Transaction.CardId` nullable FK | Auditoría por tarjeta sin tabla de junction. Nullable para permitir futuros tipos de transacción que no provengan de una tarjeta. | Permite `NULL` en la columna, lo que requiere `LEFT JOIN` al filtrar por tarjeta. Aceptable dado que la alternativa (junction table) agrega complejidad sin beneficio para relación 1:N. |
| `AccountNumber` como `long` | Representa un número de cuenta bancaria real (hasta 19 dígitos). Mapeado a `bigint` en SQL Server con índice único. | No soporta números de cuenta con letras o caracteres especiales (suficiente para el dominio). |

### Value object `Money`

`Balance` y `Transaction.Amount` usan un value object `Money` en vez de `decimal` crudo.

**Beneficios:**
- Imposible representar montos negativos — el factory method `Money.From(decimal)` lo rechaza.
- La resta entre `Money` lanza excepción si el resultado sería negativo — previene bugs de saldo negativo a nivel de tipo.
- Redondeo automático a 2 decimales — elimina errores de precisión por operaciones intermedias.
- EF Core lo persiste como `decimal(18,2)` mediante value conversion — transparente para la base de datos.

**Trade-off:** Agrega una capa de indirección. Los handlers deben convertir `Money.Amount` a `decimal` en el boundary de respuesta HTTP. En un dominio financiero esto es deseable porque centraliza las reglas monetarias en un solo lugar.

> **Nota para producción:** En un sistema real se extendería con soporte multi-moneda (`Money(decimal, Currency)`) y reglas de redondeo específicas por moneda.

### Concurrencia en retiros — Serializable + rowversion

El handler de retiro usa **doble protección**:

1. **Transacción Serializable** — SQL Server adquiere range locks sobre las filas leídas. Requests concurrentes al mismo account se serializan: el segundo request **espera** a que el primero haga commit antes de leer el saldo.

2. **`rowversion` (concurrencia optimista)** — si por algún edge case dos transacciones leen la misma fila, EF Core detecta el conflicto al hacer `UPDATE` y lanza `DbUpdateConcurrencyException` → middleware → HTTP 409.

```
Request A: BEGIN TRAN (Serializable)
Request A: SELECT Account → range lock, lee Balance=1000
Request B: BEGIN TRAN (Serializable)
Request B: SELECT Account → BLOQUEADO (esperando a A)
Request A: UPDATE Balance=800 → COMMIT → libera locks
Request B: SELECT Account → lee Balance=800 (dato fresco)
Request B: UPDATE Balance=600 → COMMIT
```

**Trade-off:** Mayor contención bajo carga alta — requests se serializan por cuenta. Para un ATM esto es correcto: dos retiros de la misma cuenta *deben* serializarse. En un sistema de alta frecuencia de transacciones se podría usar `RepeatableRead` (bloquea solo filas leídas, no rangos) y confiar más en el retry del cliente ante 409.

**Abstracción limpia — `ITransactionScope`:**

La interfaz `ITransactionScope` (en Application) expone solo `CommitAsync` y `IAsyncDisposable`. La implementación en Infrastructure wrappea `IDbContextTransaction` de EF Core. El handler no tiene dependencia directa a EF Core — si se cambia de ORM, solo se reemplaza el adapter.

> **Nota para producción:** En un sistema con colas de mensajes (ej. Azure Service Bus), el retiro se modelaría como un comando idempotente con outbox pattern, eliminando la necesidad de transacciones serializables y permitiendo eventual consistency.

### Validación — factory method en commands

Se reemplazó FluentValidation como pipeline behavior de MediatR por un **factory method estático `Create`** en cada command y query. El endpoint invoca `Create`, que retorna `Result<T>`: si la validación falla, se responde 400 directamente sin enviar el command a MediatR.

```csharp
var command = WithdrawCommand.Create(cardNumber, request.Amount);
if (!command.IsSuccess)
    return Results.BadRequest(new ErrorResponse(command.ErrorCode!, command.ErrorMessage!));
var result = await sender.Send(command.Value);
```

**Motivo técnico:** La resolución de genéricos abiertos en .NET DI (`IPipelineBehavior<TRequest, Result<TResult>>`) no puede deconstruir `Result<TResult>` para inferir `TResult`, lo que impedía que el `ValidationBehavior` se resolviera correctamente. El factory method es más explícito, testeable y garantiza que un command inválido **nunca se construya** — la invalidez es irrepresentable.

**Trade-off:** Las reglas de validación quedan acopladas al command en vez de estar en una clase separada. Para commands simples con 1-2 reglas esto es una ventaja (menos archivos, menos indirección). Para commands con validación compleja (múltiples campos, reglas condicionales, validaciones async), FluentValidation en un archivo dedicado escalaría mejor.

### Cache — solo en operaciones, no en saldo

| Endpoint | Cacheado | Motivo |
|---|---|---|
| `GET /account/operations` | Si (TTL 60s) | Historial es append-only; lecturas repetidas de la misma página son redundantes. |
| `GET /account/balance` | No | El saldo debe ser en tiempo real para garantizar precisión antes de un retiro. |

**Invalidación:** al completar un retiro exitoso se invalida todo el prefijo `operations:{accountId}:` del cache — todas las páginas de esa cuenta se limpian.

**Abstracción `ICacheService`:** La implementación actual es in-process (`IMemoryCache`). `RemoveByPrefixAsync` mantiene un `HashSet<string>` interno con las keys activas. Migrar a Redis requiere únicamente implementar la interfaz con `StackExchange.Redis` — sin cambios en handlers.

> **Nota para producción:** `IMemoryCache` no escala horizontalmente (cada instancia tiene su propio cache). Con múltiples réplicas, Redis o similar sería necesario. El diseño con `ICacheService` hace que esa migración sea un cambio de una sola clase.

### Lookup de tarjeta vs cuenta en el withdrawal

El handler de retiro hace **dos queries separadas** en un orden específico:

1. `cardRepo.GetByCardNumberAsync(cardNumber)` → si no existe → `Atm.CardNotFound`
2. `accountRepo.GetByIdAsync(card.AccountId)` → si no existe → `Atm.AccountNotFound`

**Motivo:** La tarjeta es el punto de entrada del JWT (el claim `cardNumber` identifica al usuario). Buscar primero la tarjeta y luego navegar a su cuenta produce error codes semánticamente correctos: "tarjeta no encontrada" cuando el problema es la tarjeta, "cuenta no encontrada" cuando el problema es la cuenta.

> **Nota para producción:** En un sistema real nunca existiría una tarjeta sin cuenta (integridad referencial lo garantiza), por lo que `Atm.AccountNotFound` es un guard defensivo que no debería activarse. Es preferible tenerlo como safety net.

### Otras decisiones

| Decisión | Motivo | Trade-off |
|---|---|---|
| **MediatR para todo handler** | Desacoplamiento entre endpoint y lógica de negocio; pipeline extensible (logging, validación). | Agrega indirección — cada operación pasa por el mediator en vez de ser un método directo. Para una API de 4 endpoints es over-engineering en el sentido estricto, pero demuestra el patrón requerido por el challenge. |
| **Mapping manual (sin AutoMapper)** | Explícito y sin magia. Cada `*Response.cs` construye el DTO directamente. | Más código manual al agregar campos. En proyectos con muchos DTOs, AutoMapper/Mapster reduce boilerplate. Para 4 responses el mapping manual es más claro. |
| **`Result<T>` single-error** | Flujo de errores explícito sin excepciones para control flow. Error codes con formato `<Module>.<Name>` (ej: `Atm.InvalidPin`). | No soporta múltiples errores simultáneos. Suficiente para validaciones secuenciales (verificar primero A, luego B). Para formularios con validación de múltiples campos en paralelo, se necesitaría `Result<T, List<Error>>`. |
| **Migraciones manuales** | Nunca se llama `Migrate()` en startup — evita race conditions en múltiples instancias y da control explícito sobre cuándo se modifica el schema. | Requiere paso adicional en el deploy. El `efbundle` en el entrypoint de Docker automatiza esto para el entregable. |
| **Respawn en integration tests** | Limpieza rápida de tablas sin recrear la base de datos entre tests. | Requiere una base de datos real corriendo (no in-memory). Pero eso es el punto: los tests validan contra SQL Server real, no contra un sustituto. |
| **CardNumber en texto plano** | Simplifica el lookup por `CardNumber` — un `WHERE` directo en vez de hashear y comparar. | **No apto para producción.** Ver sección de mejoras de seguridad pendientes. |
| **Serilog + Seq** | Logging estructurado con UI de búsqueda. `LoggingBehavior` complementa con contexto de negocio (tipo de command, duración, resultado). | Seq agrega un servicio más al docker-compose. Justificado por la trazabilidad que aporta. |

---

## Test de concurrencia — verificación por invariante

El endpoint `POST /account/withdraw` usa `rowversion` + transacción Serializable. El test de integración **no exige** que un request específico obtenga 200 y otro 409, ya que eso depende de timing — algo que `Task.WhenAll` no garantiza.

En su lugar, el test dispara **5 requests concurrentes** y verifica **invariantes de integridad de datos**:

1. **Al menos uno** retorna 200 (el sistema no está roto).
2. **Todos** retornan 200 ó 409 (ningún otro status code es aceptable).
3. **El saldo final** es exactamente `saldo_inicial - (cantidad_exitosas × monto)`.

La tercera aserción demuestra que no hubo *double-spend* ni deducción fantasma. El mecanismo de concurrencia se valida por su **efecto observable** en los datos, no por el timing de las respuestas HTTP.

---

## Quality gates

| Gate | Comando |
|---|---|
| Format | `dotnet format --verify-no-changes` |
| Build | `dotnet build -c Release -warnaserror` |
| Unit tests | `dotnet test -c Release --filter "Category=Unit"` |
| Integration tests | `dotnet test -c Release --filter "Category=Integration.Api"` |
| Domain coverage | 100% line coverage en `AtmApi.Domain` |

---

## Mejoras de seguridad pendientes

Las siguientes mejoras se listan como trabajo futuro; no están implementadas en esta versión.

### 1. HMAC-SHA256 en retiros

Header `X-Signature` calculado como `HMAC-SHA256(amount|cardNumber, secret)`. El servidor recomputa y rechaza en caso de mismatch.

**Motivación:** Previene tampering del campo `amount` en tránsito incluso con JWT válido. HTTPS protege el canal, pero un proxy comprometido podría modificar el body. El HMAC añade integridad independiente del transporte.

**Impacto:** Requiere `ISignatureService` en Application + `HmacSignatureService` en Infrastructure + pre-request script en Postman.

### 2. PCI DSS — almacenamiento del CardNumber

El PAN se almacena en texto plano. En producción, almacenar el PAN requiere certificación PCI DSS. Alternativas:

- **ProviderCardId (Guid) + LastFourDigits** — el PAN nunca toca la base de datos.
- **SHA-256 del PAN** — hash para lookup + últimos 4 dígitos para display.

### 3. Log masking granular

Implementar `Serilog.Enrichers.Sensitive` o destructuring policies con atributos `[Sensitive]` para masking automático a nivel de campo. La infraestructura de logging está preparada para recibirlo sin cambios estructurales.

### 4. Rate limiting

No hay rate limiting en ningún endpoint. En producción, `POST /auth/login` debería tener rate limiting por IP y por `cardNumber` para mitigar ataques de fuerza bruta al PIN — los 4 intentos del dominio no reemplazan protección a nivel de infraestructura.

### 5. Refresh tokens

El JWT actual no tiene mecanismo de refresh. Expirado el token, el usuario debe autenticarse de nuevo con tarjeta y PIN. En producción se implementaría un flujo de refresh token con rotación.

---

## Stack tecnológico

| Categoría | Tecnología |
|---|---|
| Runtime | .NET 8 — Minimal APIs |
| CQRS | MediatR |
| Persistencia | EF Core 8 + SQL Server 2022 |
| Autenticación | JWT Bearer |
| Hash de PIN | BCrypt.Net-Next |
| Logging | Serilog + Seq |
| Cache | IMemoryCache (via `ICacheService`) |
| Contenedores | Docker + docker-compose |
| Unit tests | xUnit + NSubstitute + FluentAssertions + Coverlet |
| Integration tests | WebApplicationFactory + Respawn |
