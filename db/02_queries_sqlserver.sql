/* =============================================================================
   Sección 3 — Parte B: Consultas (SQL Server / T-SQL)
   Usa JOINs, GROUP BY y paginación (OFFSET/FETCH).
   ============================================================================= */

/* -----------------------------------------------------------------------------
   1) Listado paginado de tickets filtrado por Status y Priority,
      incluyendo el total de comentarios por ticket y el nombre del creador.

   Parámetros: @Status, @Priority (NULL = sin filtrar), @Page, @PageSize.
   ----------------------------------------------------------------------------- */
DECLARE @Status   NVARCHAR(20) = 'Open';
DECLARE @Priority NVARCHAR(20) = NULL;
DECLARE @Page     INT = 1;
DECLARE @PageSize INT = 10;

SELECT
    t.Id,
    t.Title,
    t.Priority,
    t.Status,
    t.CreatedAt,
    u.DisplayName                         AS CreatedByName,
    COUNT(c.Id)                           AS CommentCount
FROM dbo.Tickets AS t
INNER JOIN dbo.Users AS u           ON u.Id = t.CreatedBy
LEFT  JOIN dbo.Comments AS c        ON c.TicketId = t.Id
WHERE (@Status   IS NULL OR t.Status   = @Status)
  AND (@Priority IS NULL OR t.Priority = @Priority)
GROUP BY t.Id, t.Title, t.Priority, t.Status, t.CreatedAt, u.DisplayName
ORDER BY t.CreatedAt DESC
OFFSET (@Page - 1) * @PageSize ROWS
FETCH NEXT @PageSize ROWS ONLY;


/* -----------------------------------------------------------------------------
   2) Top 5 usuarios que más tickets crearon en el último mes.
   ----------------------------------------------------------------------------- */
SELECT TOP (5)
    u.Id,
    u.DisplayName,
    u.Email,
    COUNT(t.Id) AS TicketsCreated
FROM dbo.Users AS u
INNER JOIN dbo.Tickets AS t ON t.CreatedBy = u.Id
WHERE t.CreatedAt >= DATEADD(MONTH, -1, SYSUTCDATETIME())   -- rango SARGable (no aplica función sobre la columna)
GROUP BY u.Id, u.DisplayName, u.Email
ORDER BY TicketsCreated DESC, u.DisplayName ASC;


/* -----------------------------------------------------------------------------
   3) Buscar tickets donde @q aparezca en Title o Description (case-insensitive).
      En SQL Server con collation por defecto (CI), LIKE ya es case-insensitive.
      Se evita aplicar LOWER() sobre la columna para no romper el uso de índices.
   ----------------------------------------------------------------------------- */
DECLARE @q NVARCHAR(200) = 'portal';

SELECT
    t.Id, t.Title, t.Status, t.Priority, t.CreatedAt
FROM dbo.Tickets AS t
WHERE t.Title       LIKE N'%' + @q + N'%'
   OR t.Description LIKE N'%' + @q + N'%'
ORDER BY t.CreatedAt DESC;


/* -----------------------------------------------------------------------------
   4) Tickets "atrasados": creados hace más de @Dias días y NO cerrados.
   ----------------------------------------------------------------------------- */
DECLARE @Dias INT = 7;

SELECT
    t.Id,
    t.Title,
    t.Status,
    t.Priority,
    t.CreatedAt,
    DATEDIFF(DAY, t.CreatedAt, SYSUTCDATETIME()) AS DiasAbierto
FROM dbo.Tickets AS t
WHERE t.Status <> 'Closed'
  AND t.CreatedAt < DATEADD(DAY, -@Dias, SYSUTCDATETIME())   -- SARGable: comparación directa de la columna
ORDER BY t.CreatedAt ASC;
