# Guión de demo / entrevista (~5 minutos)

Guión hablado para mostrar el proyecto con calma y sin improvisar. Practicarlo en voz alta una vez antes de la entrevista.

## Checklist pre-demo

- [ ] .NET SDK 10 instalado (`dotnet --version`)
- [ ] Node 20+ / npm (`node -v`)
- [ ] Puertos libres: **5080** (API) y **5173** (SPA)
- [ ] Estás en la raíz del repo
- [ ] Terminal 1 lista para API; Terminal 2 lista para SPA
- [ ] Credenciales seed a mano: `demo` / `Password1!`

## Arranque (antes del reloj)

```bash
# Terminal 1
dotnet run --project src/TaskManagement.Api --launch-profile http

# Terminal 2
cd client && npm install && npm run dev
```

Abrir:

- SPA: http://localhost:5173
- Swagger (backup): http://localhost:5080/swagger

---

## Artefactos de entrevista

- User story: [USER_STORY.md](USER_STORY.md)
- GenAI (prompt + validación): [GENAI.md](../GENAI.md)

## Minuto a minuto

### 0:00–1:00 — Contexto y arranque

**Decí:**  
“Partimos de la user story en `docs/USER_STORY.md`: un usuario registra/loguea y gestiona solo sus tasks. Es Clean Architecture en .NET 10. La API usa ADO.NET nativo contra SQLite — sin EF, sin Dapper y sin MediatR. El frontend es React + Vite + TypeScript. Al arrancar, la API crea el esquema y carga seed. Cómo usamos GenAI está documentado en `GENAI.md` (raíz del repo).”

**Mostrá:**  
Swagger o la SPA ya levantados.

### 1:00–2:00 — Auth (JWT + refresh)

**Hacé:** Login en la SPA con `demo` / `Password1!`.

**Decí:**  
“El login emite un access JWT de 15 minutos y un refresh de 7 días. El refresh se guarda hasheado en una tabla `RefreshTokens`, con rotación y revocación. Las contraseñas van con BCrypt.”

Si preguntan por seguridad extra:  
“También hay rate limiting en login/register (10/min por IP) y lockout tras 5 fallos de login por username durante 5 minutos.”

### 2:00–3:30 — CRUD + ownership

**Hacé:**

1. Crear una task (título, status `Todo` o `InProgress`).
2. Editarla (cambiar status a `Done`).
3. Borrarla (hard delete).
4. Mencionar que la lista solo muestra tasks del usuario autenticado.

**Decí:**  
“El CRUD está protegido con `[Authorize]`. No hay roles: la autorización es por ownership — si pedís una task de otro usuario, respondemos 404 para no filtrar existencia.”

Opcional (si hay tiempo): en Swagger, login como `alice` y mostrar que no ve las tasks de `demo`.

### 3:30–4:30 — Arquitectura + tests

**Decí:**  
“Capas: Domain sin dependencias; Application con casos de uso e interfaces; Infrastructure con repositorios ADO.NET, JWT y BCrypt; Api solo orquesta DI y HTTP. Desarrollamos con TDD: unitarias de Application con mocks, e integración de repositorios y endpoints contra SQLite real.”

**Si preguntan “¿por qué el data layer no tiene unit tests?”:**  
“Los repositorios son ADO.NET fino — SQL + parámetros + mapeo. Mockear `SqliteConnection` no prueba el SQL real. Preferí integration tests con SQLite temporal (`SqliteRepositoryTests`): mismo camino que producción, sin ORM. Application sí va unitaria con puertos mockeados; la API con `WebApplicationFactory`.”

**Mostrá (si alcanza):**

```bash
dotnet test TaskManagement.slnx
```

### 4:30–5:00 — Cierre

**Decí:**  
“El repo incluye README, plan en `docs/PLAN.md`, CI con GitHub Actions, y Docker Compose para la API. Si tuviera más tiempo, sumaría observabilidad y persistir el lockout fuera de memoria.”

Preguntá: “¿Querés que profundice en alguna capa o en el flujo de refresh?”

---

## Frases clave (memorizá estas)

| Tema | Frase |
|------|--------|
| Clean Architecture | “Las dependencias apuntan hacia adentro; Domain no conoce Infrastructure.” |
| ADO.NET | “SQL explícito, mapeo manual, sin ORM — requisito de la prueba.” |
| Auth | “JWT corto + refresh rotativo hasheado en BD.” |
| Authz | “Sin roles: solo dueño del recurso.” |
| TDD | “Primero el test en rojo, luego el mínimo código en verde.” |
| Data layer tests | “Unitarias en Application; DAL con SQLite real — mockear ADO.NET no valida el SQL.” |

---

## Plan B (si la SPA falla)

1. Abrí solo Swagger: http://localhost:5080/swagger  
2. `POST /api/auth/login` con `demo` / `Password1!`  
3. Authorize con el `accessToken`  
4. `GET/POST /api/tasks`  
5. Corré `dotnet test TaskManagement.slnx` y explicá arquitectura con el diagrama del README/PLAN

---

## Comandos de emergencia

```bash
# Matar proceso en 5080 si quedó colgado
# Linux:
fuser -k 5080/tcp

# Reinstalar client
cd client && rm -rf node_modules && npm install && npm run dev
```
