# RomaPro — Plataforma Administrativa

Plataforma web administrativa para B&S construida con **Clean Architecture** sobre **.NET 10 LTS**, ASP.NET Core MVC, EF Core 10 y SQL Server.

## Arquitectura

```
src/
├── RomaPro.Domain/          # Entidades y reglas de negocio puras (sin dependencias)
├── RomaPro.Application/     # Casos de uso, interfaces, permisos RBAC, DTOs
├── RomaPro.Infrastructure/  # EF Core, Identity, auditoría, storage seguro, exportación
├── RomaPro.Web/             # MVC: shell con menú dinámico, áreas por módulo
tests/RomaPro.UnitTests/     # xUnit: reglas de dominio y seguridad de infraestructura
```

## Módulos

| Módulo | Estado |
|---|---|
| Núcleo (Identity, RBAC, auditoría, menú dinámico) | ✅ |
| Gestión de Asociados de Negocio (piloto) | ✅ |
| Talento Humano / Compras / Inventarios / Mantenimiento / Notificaciones / Oficios | 📋 próximos |

**Agregar un módulo nuevo** = implementar `IModuloRegistro` (permisos + menú) + registrar en `Program.cs` + entidades/configuración/seeder en Infrastructure.

## Seguridad (Zero Trust / OWASP)

- Login con lockout (5 intentos) + rate limiting por IP; mensajes anti-enumeración
- RBAC server-side en cada petición (policy provider dinámico; permisos jamás en la cookie)
- Auditoría automática con diff JSON (quién/cuándo/qué cambió) en la misma transacción
- Uploads: whitelist por extensión + **validación de magic bytes**, 10 MB máx, GUID fuera de wwwroot
- Cookies HttpOnly/Secure/SameSite, antiforgery global, cabeceras nosniff/X-Frame-Options/Referrer-Policy
- Path traversal bloqueado en lectura/escritura de archivos

## Ejecutar

```bash
dotnet ef database update --project src/RomaPro.Infrastructure --startup-project src/RomaPro.Web
dotnet run --project src/RomaPro.Web
```

Seed inicial: usuario `admin@romapro.local` con la contraseña de `Semilla:AdminPassword` (user-secrets o variable de entorno).

**Importante:** no hay contraseña por defecto. En Production el arranque **falla** si `Semilla:AdminPassword` no está configurada; en Development el admin no se crea hasta configurarla.

## Tests

```bash
dotnet test
```
