# Tareas del proyecto — Conway Game of Life API

Derivado de [premise.md](premise.md). Orden sugerido: dominio y pruebas primero, luego persistencia y API.

## Flujo Git (convención)

- Por **bloque de tareas** (p. ej. sección 4 o una sub-tarea grande): rama `feature/task-{n}-{slug-corto}` o `feature/{tema}`.
- **Commits** pequeños y con mensaje claro (`feat`, `fix`, `test`, `docs`, `chore`) mientras avanzas en la rama.
- Al terminar el bloque: **merge a `main`** con merge commit explícito (`--no-ff`) y mensaje que nombre la rama o el objetivo.

---

## 1. Alcance y contrato

- [x] **1.1** Definir representación del tablero (celdas vivas/muertas, tamaño finito vs infinito sparse, formato JSON de entrada/salida).
- [x] **1.2** Documentar supuestos explícitos (bordes del tablero, toroidal vs muerto fuera, IDs, límites de tamaño/pasos) en README o `requirements/assumptions.md`.
- [x] **1.3** Listar casos borde del dominio (tablero vacío, una celda, ya estable/oscilador, `X` = 0, tablero inexistente, etc.).

## 2. Motor del juego (lógica pura)

- [x] **2.1** Implementar reglas de Conway (vecinos, nacimiento/supervivencia/muerte) sobre el modelo elegido.
- [x] **2.2** Implementar un paso: `NextState(board)`.
- [x] **2.3** Implementar `AdvanceBy(board, n)` reutilizando un paso (evitar duplicar lógica).
- [x] **2.4** Implementar detección de “estado final” según criterio acordado en 1.2 (estático, oscilador de periodo conocido, o ambos) y tope máximo de iteraciones.
- [x] **2.5** Asegurar complejidad razonable por paso (p. ej. O(celdas activas) si se usa representación sparse).

## 3. Persistencia (requisito no funcional)

- [x] **3.1** Elegir almacenamiento que sobreviva a reinicio del proceso (p. ej. SQLite, archivo JSON en volumen, etc.).
- [x] **3.2** Persistir tableros con ID estable; operaciones de lectura/escritura por ID.
- [x] **3.3** (Opcional recomendado) Considerar acceso concurrente (lecturas/escrituras simultáneas al mismo ID) y documentar o implementar mitigación mínima.

## 4. API HTTP (requisitos funcionales)

- [x] **4.1** `POST` (o equivalente) subir estado inicial del tablero → **201** con **ID** del tablero.
- [x] **4.2** `GET` (o equivalente) siguiente estado para un ID → devuelve siguiente generación.
- [x] **4.3** Obtener estado a **X** pasos de distancia para un ID (query o ruta clara).
- [x] **4.4** Obtener **estado final** para un ID con parámetro de máximo de intentos; si no concluye en ese tope → **error HTTP** coherente con cuerpo/mensaje útil (sin filtrar detalles internos en producción).
- [x] **4.5** Validar todas las entradas; respuestas de error consistentes (p. ej. problema detallado o DTO de error propio).
- [x] **4.6** Mantener Swagger/OpenAPI actualizado (resúmenes, ejemplos si aplica).

## 5. Integración en ASP.NET Core

- [x] **5.1** Estructura en capas alineada al ejemplo del documento: Controllers, Services, Models, capa de datos (nombres pueden adaptarse al repo).
- [x] **5.2** Registrar servicios en DI (`Program.cs`); interfaces donde facilite pruebas.
- [ ] **5.3** Configuración por entorno (`appsettings.json`, `appsettings.Development.json`); constantes configurables (p. ej. tope máximo por defecto, rutas de DB).
- [ ] **5.4** Logging estructurado: Info para operaciones normales, Warning/Error con contexto suficiente; no exponer stack traces al cliente en producción.

## 6. Calidad y pruebas

- [x] **6.1** Proyecto de pruebas (xUnit o MSTest) referenciando el ensamblado de dominio/servicios.
- [x] **6.2** Tests unitarios del motor: patrones conocidos (bloque, blinker), bordes, tablero vacío, avance N pasos, corte por máximo de intentos en “final state”.
- [x] **6.3** Tests de integración de API (p. ej. `WebApplicationFactory`) para flujos felices y errores 404/400/409 según diseño.
- [ ] **6.4** Cobertura fuerte en lógica crítica (objetivo orientativo 80%+ en módulo del motor, según recomendación del cliente).

## 7. Listo para entrega / producción (recomendaciones Nortal)

- [ ] **7.1** **README**: descripción del problema, cómo ejecutar localmente, decisiones de arquitectura, supuestos y trade-offs.
- [ ] **7.2** Dockerfile coherente con el proyecto (el `.csproj` ya contempla Docker); instrucciones de build/run si difieren de local.
- [ ] **7.3** Revisar seguridad básica: validación de payload, tamaños máximos, sin secretos en código; variables de entorno para secretos si los hubiera.
- [ ] **7.4** Preparar notas breves para la entrevista: arquitectura, persistencia, escalabilidad posible (caché, partición por ID, etc.).

## 8. Limpieza opcional del template

- [x] **8.1** Eliminar o aislar `WeatherForecast` cuando la API real esté completa (solo si se desea un repo limpio para revisión).

---

## Referencia rápida — requisitos obligatorios del challenge

| Requisito | Tareas relacionadas |
|------------|---------------------|
| Subir tablero → ID | 1.x, 3.x, 4.1 |
| Siguiente estado | 2.2, 4.2 |
| Estado a X pasos | 2.3, 4.3 |
| Estado final + error si no converge | 2.4, 4.4 |
| Estado tras reinicio del servicio | 3.x |
| Sin autenticación | Por defecto no implementar |
| Production ready + documentación | 5.x, 6.x, 7.x |
