# EcoTransform API - Primera fase

API REST para autenticación, perfiles y gestión de proveedores, materias primas, productos y reglas de clasificación.

## Ejecutar la API

Desde la carpeta raíz:

```powershell
dotnet run --project "EcoTransform.Api.Fase1/EcoTransform.Api.Fase1.csproj" --launch-profile http
```

Swagger estará disponible en `http://localhost:5251/swagger`.

## Ejecutar el frontend

```powershell
cd ecotransform-web
npm install
npm start
```

Angular estará disponible en `http://localhost:4200` y redirigirá `/api` hacia la API.

## Base de datos

La API usa SQL Server mediante `EcoTransformDB` en `appsettings.Development.json`.
Antes de ejecutar, la base de datos debe contener las tablas requeridas y los usuarios con sus roles.

## Seguridad

- Inicio de sesión con JWT.
- Permisos asociados a cada perfil (`Models/Perfil.cs`, `CatalogoPerfiles`). Al iniciar, la API los sincroniza con las tablas `Permisos` y `RolesPermisos` (se desactiva con `Seguridad:SincronizarPermisos=false`).
- Validación de usuario activo y perfil vigente en cada petición.
- Operaciones de escritura protegidas por políticas y roles.
- Política de clave: 8 a 128 caracteres con mayúscula, minúscula, número y símbolo.
- Bloqueo de cuenta: 3 intentos fallidos bloquean el acceso 15 minutos (HTTP 423).
- Recuperación de contraseña: `POST /api/auth/olvide-clave` envía un enlace de un solo uso (30 minutos) y `POST /api/auth/restablecer-clave` fija la nueva clave y desbloquea la cuenta. La respuesta es idéntica exista o no el correo.

### Configuración

| Clave | Uso |
| --- | --- |
| `Jwt:Clave` | Clave de firma. Si falta se genera una aleatoria en cada arranque (las sesiones y enlaces de recuperación se invalidan al reiniciar). Defínela en producción. |
| `Smtp:Servidor`, `Smtp:Puerto`, `Smtp:Ssl`, `Smtp:Usuario`, `Smtp:Clave`, `Smtp:Remitente` | Envío de correos. En Development, sin SMTP, el enlace de recuperación se escribe en el log. |
| `Recuperacion:UrlBase` | URL del frontend usada en el enlace (por defecto `http://localhost:4200`). |
| `Seguridad:SincronizarPermisos` | `true` por defecto. |

## Clasificación de lotes

- `GET /api/lotes`, `GET /api/lotes/{id}` y `GET /api/lotes/{id}/clasificaciones` (permiso `Lotes.Leer`).
- `POST /api/lotes/{id}/clasificar` con `{ "reglaId": n }` (permiso `ClasificacionLotes.Ejecutar`, perfil Recepción). Aprueba el lote si pureza ≥ mínimo y contaminación ≤ máximo de la regla, y registra la decisión en el historial.
- Respuestas: `201` clasificado, `400` regla inexistente o inactiva, `404` lote inexistente, `409` regla de otra materia prima, `422` lote sin mediciones.

## Pruebas

```powershell
dotnet test "EcoTransform.Api.Fase1.Tests/EcoTransform.Api.Fase1.Tests.csproj"
cd ecotransform-web
npm test -- --watch=false
```

Las pruebas de la API usan repositorios en memoria (no requieren SQL Server ni SMTP) y cubren clave segura, bloqueo, recuperación, permisos por perfil y clasificación de lotes.

## Estructura MVC con Angular

El proyecto conserva Angular como capa Vista y organiza el API .NET como Controlador, Modelo y persistencia. La estructura queda explícita en el código:

- **Modelo:** `EcoTransform.Api.Fase1/Models` y `Contracts` representan entidades y solicitudes/respuestas.
- **Vista:** `ecotransform-web/src/app/Views` contiene la interfaz Angular, el inicio de sesión y las pantallas de módulos.
- **Controlador:** `EcoTransform.Api.Fase1/Controllers` recibe las solicitudes REST y coordina las respuestas.
- **Lógica y acceso a datos:** `Services` aplica reglas de negocio y `Data` consulta SQL Server.

```text
EcoTransform.Api.Fase1/
  Controllers/  -> Controladores MVC / API REST
  Models/       -> Modelos
  Contracts/    -> DTO de entrada y salida
  Services/     -> Reglas de negocio
  Data/         -> Repositorios SQL

ecotransform-web/src/app/
  Views/        -> Vistas Angular (HTML y componentes)
  *.service.ts  -> Servicios de la interfaz
```

Así se conserva el frontend Angular y se separan las vistas, controladores, modelos, reglas y datos. Las vistas son Angular; no se reemplazan por Razor.
## Arquitectura

```text
Angular --> Controladores --> Servicios --> Repositorios SQL --> SQL Server
          \\--> JWT y políticas de autorización
```

Los módulos implementados incluyen proveedores, materias primas, productos, reglas de clasificación, clasificación de lotes y administración de usuarios.

## Base SQL Server organizada por esquemas (55 tablas)

Antes de iniciar la API en una base nueva o en la base que contiene las 21 tablas de la primera fase, respalda la base y ejecuta en `EcoTransformDB` el script `database/001_EcoTransform_55Tablas_Esquemas.sql` desde SQL Server Management Studio. El script conserva las tablas existentes, las mueve de `dbo` a esquemas funcionales y agrega 34 tablas relacionadas con trazabilidad, calidad, costos, fabricación virtual, simulación y reportes.

Esquemas: `seguridad`, `abastecimiento`, `catalogo`, `operaciones`, `inventario`, `calidad`, `fabricacion`, `costos`, `simulacion` y `reportes`. Las consultas de esta API ya apuntan a esos esquemas. Las rutas REST y la aplicación Angular se mantienen iguales.

El script no borra tablas ni datos. Revisa el resumen de conteo que devuelve antes de iniciar la API.