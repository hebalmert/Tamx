# CLAUDE.md — Guía de arquitectura y convenciones de Tamx

> Documento de referencia para desarrolladores (humanos y asistentes de IA).
> **Regla única:** todo lo que se construya nuevo debe replicar exactamente el
> estilo y el patrón por capas descritos aquí. La estructura es predecible y
> auto-documentada a propósito: cualquiera que llegue al código debe reconocer
> el patrón de inmediato. Ante la duda, copia la entidad `Zone` como plantilla.

---

## 1. Qué es

SaaS **multi-tenant de gestión de órdenes de servicio** (.NET 10). Backend API
REST (ASP.NET Core) + frontend Blazor WebAssembly. La tenencia gira en torno a
`Corporation` (cada entidad lleva `CorporationId`) suscrita a un `SoftPlan`.

> Nota de dominio: el modelo nació como laboratorio dental y hoy se orienta a
> taller automotriz. Conviven artefactos dentales residuales (`Patient`,
> `WorkOrderDetailTooth`, archivos `Material*.cs` cuyas clases se llaman
> `Product*`) con el flujo automotriz activo (`Vehicle`, VIN, catálogo NHTSA).

---

## 2. Proyectos y dependencias

```
AppBacken (API host, ASP.NET Core Web)
   → AppServiceX   (fachada/seam, pass-through 1:1)
      → AppService (servicios de negocio CRUD + JWT)
         → AppInfra (DataContext EF, Identity, Mapster, cripto, errores)
            → Domain / DomainLogic / xLanguage
AppFront (Blazor WASM) → xHttpService → API
Transversales: xFiles, xNotification, xLanguage, xPayments*
```

`xLanguage` (hoja) ← `DomainLogic` ← `Domain`. Todo lo demás cuelga de ahí.

| Proyecto | Rol |
|----------|-----|
| **Tamx.AppBacken** | API host. Controllers, Program.cs, DI, Migrations, Seed |
| **Tamx.AppServiceX** | Fachada: `IXxxServiceX` pass-through a `IXxxService`. Seam para caché/orquestación futura |
| **Tamx.AppService** | Lógica de negocio. Un servicio CRUD por entidad + Auth/JWT |
| **Tamx.AppInfra** | `DataContext`, `*Config` EF, `TransactionManager`, `HttpErrorHandler`, `UserHelper`, cripto |
| **Tamx.Domain** | Entidades POCO (Identity `User` incluido) |
| **Tamx.DomainLogic** | Shared kernel: enums, `ActionResponse<T>`, DTOs, `PaginationDTO`, settings |
| **Tamx.xLanguage** | i18n RESX es/en (`Resource.resx` / `Resource.es.resx`) |
| **Tamx.AppFront** | Blazor WASM (SPA) |
| **Tamx.xHttpService** | `IRepository` genérico (cliente HTTP del frontend) |
| **Tamx.xFiles** | Excel (ClosedXML), PDF (PdfSharpCore), QR, imágenes, Azure Blob |
| **Tamx.xNotification** | Email (SendGrid + SMTP) |
| **Tamx.xPayments** | *Vacío/huérfano — placeholder sin implementar* |

---

## 3. Estilo de escritura ("por bloques")

- **Blazor en 2 archivos**: `.razor` (solo markup) + `.razor.cs`
  (`public partial class`, toda la lógica). **Nunca** `@code {}` en el markup.
- **Backend**: interfaz e implementación en carpetas hermanas
  (`InterfacesXxx/` ↔ `ImplementXxx/`), **un tipo por archivo**.
- **Una sentencia por línea.** Nada se programa en una sola línea.
- Constructores con varios parámetros → **un parámetro por línea**.
- Cadenas LINQ/fluent → **un `.Method()` por línea**, alineadas:
  ```csharp
  var query = _context.Zones
      .AsNoTracking()
      .Include(zone => zone.State)
      .Where(zone => zone.CorporationId == user.CorporationId);
  ```
- Bloques lógicos (validación / mapeo / persistencia / retorno) separados por
  **línea en blanco** y comentados en **español** cuando aclara la intención.
- **Guard clauses** en un renglón (`if (user == null) return Fail<Zone>(...);`),
  pero los cuerpos de varias sentencias **siempre con llaves**.
- Helpers privados `Success<T>()` / `Fail<T>()` para no repetir construcción.
- Lambdas nombradas con la entidad (`zone => zone.ZoneName`), **no** `x`
  (excepción: los `*Config` de EF usan `x` por convención).
- Constantes de ruta agrupadas al inicio de la clase
  (`private const string BaseUrl = "api/v1/zones";`).

---

## 4. Flujo de una feature (plantilla canónica = `Zone`)

```
FRONTEND (Tamx.AppFront)
  IndexZone.razor(.cs)      Lista paginada; lee header "Totalpages"; abre modales
     └ ModalService.ShowAsync(CreateZone | EditZone)
  CreateZone / EditZone     Wrappers modales (EditZone carga por Id con GET)
     └ hospedan ↓ y pasan OnSubmit + IsEditControl
  FormZone.razor(.cs)       EditForm + DataAnnotationsValidator + combos cascada
     └ _repository.PostAsync("/api/v1/zones", Zone)

  xHttpService · Repository → añade Bearer (TOKEN_KEY de LocalStorage),
                              devuelve HttpResponseWrapper<T>

BACKEND
  ZonesController.PostAsync(Zone)
     • [Authorize(Roles="Administrator,Auxiliar")]
     • User.GetSecurityContextOrThrow(_localizer, HttpContext) → ClaimsDTOs (tenant)
     • try/catch uniforme (ApplicationException→400, Exception→500)
     └ _unitOfWork.AddAsync(model, userClaimsInfo.UserName)
  ZoneServiceX.AddAsync      Pass-through puro
  ZoneService.AddAsync       TODA la lógica:
     1. GetCorporateUserAsync(username)  → resuelve tenant
     2. validación → Fail<T>(Resource.*) si falla
     3. model.CorporationId = user.CorporationId
     4. _context.Zones.Add(model)
     5. _transaction.SaveChangesAsync()      ← "UoW" = TransactionManager
     6. return Success(model) → ActionResponse<Zone>
     • catch → _errors.HandleErrorAsync<T>()  (traduce EF/SQL a i18n)
  ResponseHelper.Format(response)   WasSuccess=false→400 | null→204 | ok→200

FRONTEND (retorno)
  HttpResponseHandler.HandleErrorAsync → 401 logout, 400 validación… SweetAlert i18n
  éxito → ModalResult.Ok() → Index recarga + SweetAlert de éxito
```

### Responsabilidad por capa (regla de oro)

| Capa | SÍ hace | NUNCA hace |
|------|---------|------------|
| **Controller** | Autoriza, extrae claims/tenant, try/catch, delega a `…ServiceX`, `ResponseHelper.Format` | Lógica de negocio; tocar `DataContext` |
| **…ServiceX** | Pass-through (seam para caché/orquestación) | Añadir lógica hoy |
| **…Service** | Toda la lógica: tenant, validación, EF, transacción, `ActionResponse<T>` | Devolver `IActionResult`; conocer HTTP |
| **AppInfra** | `DataContext`, `*Config`, `TransactionManager`, `HttpErrorHandler` | Reglas de negocio de entidad |
| **Domain** | POCOs con `[Display]`/validación i18n + navs | Comportamiento |
| **Frontend** | Index/Form/Create/Edit por convención, vía `IRepository` + `HttpResponseHandler` | Llamar `HttpClient` directo |

---

## 5. Receta: crear una entidad nueva (en orden)

**Backend**
1. `Tamx.Domain/EntitiesXxx/Entidad.cs` — POCO. Key `Guid` (operacional) o `int`
   (catálogo). `CorporationId` + nav `Corporation?`. `[Display(Name =
   nameof(Resource.Campo), ResourceType = typeof(Resource))]` + validaciones i18n.
2. `Tamx.AppInfra/ModelConfig/EntitiesXxx/EntidadConfig.cs` —
   `IEntityTypeConfiguration<Entidad>`: `HasKey`, `NEWSEQUENTIALID()` para Guid,
   índice único que incluya `CorporationId`, FKs con `DeleteBehavior.Restrict`.
3. `Tamx.AppService/InterfacesXxx/IEntidadService.cs` — contrato:
   `ComboAsync`, `GetAsync(PaginationDTO)`, `GetAsync(Guid)`, `AddAsync`,
   `UpdateAsync`, `DeleteAsync`. Todos `ActionResponse<T>` y reciben `username`.
4. `Tamx.AppService/ImplementXxx/EntidadService.cs` — lógica con `Success/Fail`,
   `GetCorporateUserAsync`, `_transaction`, `catch → _errors.HandleErrorAsync`.
5. `Tamx.AppServiceX/Interface+Implement` — interfaz `…ServiceX` + impl
   pass-through.
6. `Tamx.AppBacken/Controllers/v1/Xxx/EntidadesController.cs` — CRUD con try/catch
   uniforme, `GetSecurityContextOrThrow`, `ResponseHelper.Format`,
   `[Authorize(Roles = "...")]` con los roles que apliquen.
7. `Tamx.AppBacken/DependencyInjection/UnitOfWorkRegistration.cs` — registrar el
   **par** `IEntidadService→EntidadService` **e** `IEntidadServiceX→EntidadServiceX`
   (ambos scoped).
8. `DataContext` — agregar `DbSet<Entidad>`; luego `Add-Migration` (assembly de
   migraciones = `Tamx.AppBacken`).
9. i18n — agregar claves en `Resource.resx` **y** `Resource.es.resx` (paridad).

**Frontend** (`Tamx.AppFront/Pages/Xxx/EntidadPage/`)
10. `IndexEntidad.razor(.cs)` — lista, `FilterComponent`, `Pagination`, lee header
    `Totalpages`, abre `CreateEntidad`/`EditEntidad` vía `ModalService`.
11. `FormEntidad.razor(.cs)` — `EditForm` + `DataAnnotationsValidator`, combos,
    parámetros `Entidad`, `OnSubmit`, `ReturnAction`, `IsEditControl`, `IsSaving`.
12. `CreateEntidad` / `EditEntidad` (`.razor(.cs)`) — wrappers modales que hospedan
    el `Form` y hacen POST/PUT vía `IRepository`.
13. `Layout/NavMenu.razor` — entrada de menú con el rol correspondiente.

---

## 6. Convenciones transversales

- **Multi-tenancy**: claim `CorporateId` en el JWT; el rol `Admin` está exento.
  Todo query filtra por `CorporationId`. Los controllers resuelven el contexto con
  `User.GetSecurityContextOrThrow(...)`.
- **Resultado uniforme**: `ActionResponse<T>` (`WasSuccess`, `Message`, `Result`).
  El controller lo traduce a HTTP con `ResponseHelper.Format`.
- **Paginación por headers**: `Totalpages` y `Counting` (expuestos vía CORS). El
  body no incluye metadatos de página. Ver `PaginationExtensions`.
- **"Unit of Work"**: no hay repositorio ni UoW real. `TransactionManager` (scoped)
  cubre Begin/Save/Commit/Rollback. Los servicios usan `DataContext` directo.
- **Errores**: `HttpErrorHandler` (servicio, no middleware) traduce excepciones
  EF/SQL a claves de `Resource`. Se invoca en el `catch` de cada servicio.
- **i18n**: RESX fuerte-tipado. Se referencia con `nameof(Resource.Clave)`.
  Mantener **paridad** entre `Resource.resx` (en) y `Resource.es.resx` (es).
- **Mapeo**: Mapster; `MapsterConfig.RegisterMappings()` está vacío → config global
  por defecto.
- **Auth frontend**: JWT en LocalStorage (`TOKEN_KEY`), `AuthenticationProviderJWT`,
  auto-logout por inactividad, `HttpResponseHandler` central para errores HTTP.
- **Roles**: `Admin`, `Administrator`, `Auxiliar`, `Cachier`, `Collector`,
  `Technician`, `Client`.

---

## 7. Deuda técnica conocida (no imitar)

- **Secretos en texto plano** en `appsettings.json` (JWT, SendGrid, Azure Storage,
  Countries API). Rotar y mover a user-secrets / Key Vault.
- **`xPayments`** vacío y sin referencias (placeholder).
- **Doble modelo de usuario**: `User : IdentityUser` coexiste con `Usuario`.
- **`CryptoService` (frontend)** es XOR + Base64 → ofuscación, no cifrado real.
- **URL del backend hardcodeada** en `AppFront/Program.cs` (cambio de entorno
  manual).
- Inconsistencias menores: `ActionResponse.WasSuccess` vs `Response.IsSuccess`;
  archivos `Materials*` con clases `Products*`; comentario "5 minutos" con
  idle-logout de 2.

---

## 8. Arranque local

- **BD**: SQL Server; connection string `DefaultConnection` en
  `Tamx.AppBacken/appsettings.json`. El `SeedDb` corre al iniciar (roles, países,
  plan, corporación, usuario admin).
- **Migraciones**: assembly = `Tamx.AppBacken`
  (`Add-Migration X`, `Update-Database`).
- **Swagger**: solo en Development, en `/swagger`.
- **Frontend**: apunta al backend por URL en `AppFront/Program.cs`.
