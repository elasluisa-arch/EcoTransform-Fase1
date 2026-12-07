# EcoTransform Web

Frontend Angular de EcoTransform. Consume la API REST de `EcoTransform.Api.Fase1` (el servidor de desarrollo redirige `/api` hacia la API).

## Funcionalidades

- Inicio de sesión, bloqueo tras 3 intentos fallidos y recuperación de contraseña (`¿Olvidaste tu contraseña?` → enlace con `?token=` → nueva clave).
- Política de clave segura validada en el formulario (8+ caracteres, mayúscula, minúscula, número y símbolo).
- CRUD de proveedores, materias primas, productos y reglas de clasificación según el perfil.
- Clasificación de lotes (Recepción clasifica con una regla de la materia prima; Gestión consulta el historial).
- Administración de usuarios (solo administrador).

## Comandos

```bash
npm install
npm start                    # http://localhost:4200
npm run build                # genera dist/
npm test -- --watch=false    # pruebas unitarias (Vitest)
```

Para ejecutar la API y las pruebas del backend consulta el `README.md` de `EcoTransform.Api.Fase1`.
