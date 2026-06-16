/* =============================================================================
   Sección 3 — Parte C: Performance básico (SQL Server)
   ============================================================================= */

/* -----------------------------------------------------------------------------
   ÍNDICE 1 — Filtro + orden del listado principal (Consulta B.1)
   El listado filtra por Status y Priority y ordena por CreatedAt. Un índice
   compuesto por (Status, Priority) permite resolver el WHERE con un seek; el
   INCLUDE convierte el índice en "covering" para las columnas devueltas,
   evitando key lookups a la tabla base.
   (Ya se crea en 01_schema_sqlserver.sql; aquí es idempotente para ejecutarlo suelto.)
   ----------------------------------------------------------------------------- */
DROP INDEX IF EXISTS IX_Tickets_Status_Priority ON dbo.Tickets;
CREATE INDEX IX_Tickets_Status_Priority
    ON dbo.Tickets (Status, Priority)
    INCLUDE (Title, CreatedAt, CreatedBy);

/* -----------------------------------------------------------------------------
   ÍNDICE 2 — FK de Comments hacia Tickets (Consulta B.1: COUNT de comentarios)
   El LEFT JOIN + COUNT agrupa comentarios por TicketId. Sin índice en la FK,
   SQL Server hace scan de Comments por cada ticket. Indexar la FK habilita un
   index seek/merge mucho más eficiente y acelera además los DELETE en cascada.
   (Ya se crea en 01_schema_sqlserver.sql; aquí es idempotente para ejecutarlo suelto.)
   ----------------------------------------------------------------------------- */
DROP INDEX IF EXISTS IX_Comments_TicketId ON dbo.Comments;
CREATE INDEX IX_Comments_TicketId
    ON dbo.Comments (TicketId);

/* (Índice complementario para la Consulta B.2 — Top usuarios por mes)
   CREATE INDEX IX_Tickets_CreatedBy_CreatedAt ON dbo.Tickets (CreatedBy, CreatedAt); */


/* -----------------------------------------------------------------------------
   CÓMO VALIDAR LA MEJORA
   ----------------------------------------------------------------------------- */
-- 1) Plan de ejecución real + estadísticas de IO y tiempo:
SET STATISTICS IO ON;
SET STATISTICS TIME ON;
-- (ejecutar la consulta con "Include Actual Execution Plan" activado en SSMS)
-- Antes  del índice: esperar Table/Clustered Index SCAN + lecturas lógicas altas.
-- Después del índice: Index SEEK, menos "logical reads", sin Key Lookup si es covering.
SET STATISTICS IO OFF;
SET STATISTICS TIME OFF;

-- 2) Comparar lecturas lógicas (logical reads) y costo estimado del plan
--    antes/después. Una caída de scans→seeks y de logical reads confirma la mejora.

-- 3) Revisar índices faltantes que sugiere el optimizador:
--    sys.dm_db_missing_index_details / dm_db_missing_index_group_stats.


/* -----------------------------------------------------------------------------
   ANTIPATRÓN IDENTIFICADO Y CORRECCIÓN
   ----------------------------------------------------------------------------- */
-- ❌ Antipatrón: aplicar una función sobre la columna filtrada la vuelve
--    "no SARGable" → el motor no puede usar el índice y hace scan completo.
--    Ejemplos a evitar:
--      WHERE YEAR(CreatedAt) = 2026                 -- función sobre la columna
--      WHERE LOWER(Title) LIKE '%x%'                -- función sobre la columna
--      SELECT *  ...                                -- trae columnas de más, rompe "covering"

-- ✅ Corrección: comparar la columna directamente contra un rango/valor:
--      WHERE CreatedAt >= '2026-01-01' AND CreatedAt < '2027-01-01'
--      WHERE Title LIKE '%x%'   (collation CI ya es case-insensitive)
--      SELECT <solo las columnas necesarias>
