# Supuestos del proyecto — Conway Game of Life API

Documento vivo alineado con las tareas 1.2–1.3 y con [`premise.md`](premise.md).

## Tablero y vecindad

- El tablero es un **rectángulo finito** de dimensiones `width` (columnas) × `height` (filas), con índices **base cero**: `column ∈ [0, width)`, `row ∈ [0, height)`.
- Las celdas no listadas en `liveCells` se consideran **muertas**.
- Los bordes son **duros (no toroidales)**: las celdas fuera del rectángulo se tratan como **muertas permanentemente** al contar vecinos (equivalente a un universo finito rodeado de muerte).

## Formato HTTP / JSON

- Cuerpo de tablero según `BoardStateDocument`: propiedades `width`, `height`, `liveCells` como arreglo de `{ "row", "column" }` (convención **camelCase** en JSON, coherente con ASP.NET Core por defecto).
- No se admiten celdas vivas duplicadas ni fuera de rango; la validación en servidor rechaza el payload con error de cliente (4xx) cuando exista la capa API.

## Identificadores de tablero

- Cada tablero almacenado tendrá un **ID opaco** (p. ej. GUID en string) generado por el servidor al crear el recurso; el cliente no elige el ID.

## Límites y “estado final”

- **Tamaño del tablero** y **número máximo de pasos** para búsqueda de estado final se acotarán por configuración (`appsettings` / variables de entorno) para evitar abusos; valores concretos se fijarán al implementar la API y la persistencia.
- **Estado final** (para el endpoint de convergencia): dos generaciones consecutivas **idénticas** (población estable). Los **osciladores** (periodo > 1) **no** se consideran “final” con esta definición inicial; si en una iteración posterior se amplía el criterio (p. ej. detección de ciclos), se actualizará este documento.

## Autenticación

- Sin autenticación ni autorización, según el enunciado del challenge.

## Persistencia

- El estado de los tableros debe **sobrevivir a reinicios** del proceso; el mecanismo concreto (p. ej. SQLite, ficheros) se documentará en el README al implementarse la tarea 3.x.
