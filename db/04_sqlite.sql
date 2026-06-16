/* =============================================================================
   Sección 3 — Variante SQLite (ejecutable con la DB del ejercicio práctico)
   Equivalencias respecto a T-SQL:
     OFFSET/FETCH        -> LIMIT ... OFFSET ...
     SYSUTCDATETIME()    -> datetime('now')
     DATEADD(MONTH,-1,.) -> datetime('now','-1 month')
     LIKE                -> case-insensitive para ASCII por defecto
   ============================================================================= */

-- ---------- Parte A: DDL ----------
PRAGMA foreign_keys = ON;

DROP TABLE IF EXISTS Comments;
DROP TABLE IF EXISTS Tickets;
DROP TABLE IF EXISTS Users;

CREATE TABLE Users (
    Id          TEXT PRIMARY KEY,
    Email       TEXT NOT NULL UNIQUE,
    DisplayName TEXT NOT NULL
);

CREATE TABLE Tickets (
    Id          TEXT PRIMARY KEY,
    Title       TEXT NOT NULL,
    Description TEXT NOT NULL,
    Priority    TEXT NOT NULL CHECK (Priority IN ('Low','Medium','High','Critical')),
    Status      TEXT NOT NULL CHECK (Status IN ('Open','InProgress','Resolved','Closed')),
    CreatedAt   TEXT NOT NULL DEFAULT (datetime('now')),
    UpdatedAt   TEXT NOT NULL DEFAULT (datetime('now')),
    CreatedBy   TEXT NOT NULL REFERENCES Users(Id)
);

CREATE TABLE Comments (
    Id        TEXT PRIMARY KEY,
    TicketId  TEXT NOT NULL REFERENCES Tickets(Id) ON DELETE CASCADE,
    Text      TEXT NOT NULL,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),
    CreatedBy TEXT NOT NULL REFERENCES Users(Id)
);

CREATE INDEX IX_Tickets_Status_Priority    ON Tickets (Status, Priority);
CREATE INDEX IX_Tickets_CreatedBy_CreatedAt ON Tickets (CreatedBy, CreatedAt);
CREATE INDEX IX_Comments_TicketId          ON Comments (TicketId);

-- ---------- Datos de ejemplo ----------
INSERT INTO Users (Id, Email, DisplayName) VALUES
    ('u-ana',  'ana@corp.com',     'Ana Pérez'),
    ('u-luis', 'luis@corp.com',    'Luis Soto'),
    ('u-sop',  'soporte@corp.com', 'Mesa de Ayuda');

INSERT INTO Tickets (Id, Title, Description, Priority, Status, CreatedAt, UpdatedAt, CreatedBy) VALUES
    ('t1', 'No puedo acceder al portal de RRHH', 'El portal devuelve error 500 intermitente.', 'High',     'Open',       datetime('now','-15 day'), datetime('now'), 'u-ana'),
    ('t2', 'Solicitud de nuevo monitor',         'Segundo monitor para nuevo ingreso.',        'Low',      'InProgress', datetime('now','-3 day'),  datetime('now'), 'u-luis'),
    ('t3', 'Caída del servicio de facturación',  'Facturación electrónica no responde.',       'Critical', 'Resolved',   datetime('now','-1 day'),  datetime('now'), 'u-ana');

INSERT INTO Comments (Id, TicketId, Text, CreatedAt, CreatedBy) VALUES
    ('c1', 't1', 'Reproducido en QA, escalando a infraestructura.', datetime('now'), 'u-luis'),
    ('c2', 't1', 'Pendiente de respuesta del proveedor.',           datetime('now'), 'u-sop'),
    ('c3', 't3', 'Se reinició el pool de aplicaciones.',            datetime('now'), 'u-luis');


-- ---------- Parte B.1: Listado paginado (Status/Priority) + #comentarios + creador ----------
SELECT t.Id, t.Title, t.Priority, t.Status, t.CreatedAt,
       u.DisplayName AS CreatedByName,
       COUNT(c.Id)   AS CommentCount
FROM Tickets t
JOIN Users u           ON u.Id = t.CreatedBy
LEFT JOIN Comments c   ON c.TicketId = t.Id
WHERE t.Status = 'Open'            -- o parámetro / NULL
GROUP BY t.Id, t.Title, t.Priority, t.Status, t.CreatedAt, u.DisplayName
ORDER BY t.CreatedAt DESC
LIMIT 10 OFFSET 0;

-- ---------- Parte B.2: Top 5 usuarios por tickets del último mes ----------
SELECT u.Id, u.DisplayName, u.Email, COUNT(t.Id) AS TicketsCreated
FROM Users u
JOIN Tickets t ON t.CreatedBy = u.Id
WHERE t.CreatedAt >= datetime('now','-1 month')
GROUP BY u.Id, u.DisplayName, u.Email
ORDER BY TicketsCreated DESC, u.DisplayName ASC
LIMIT 5;

-- ---------- Parte B.3: Búsqueda por texto en Title/Description ----------
SELECT t.Id, t.Title, t.Status, t.Priority, t.CreatedAt
FROM Tickets t
WHERE t.Title LIKE '%portal%' OR t.Description LIKE '%portal%'
ORDER BY t.CreatedAt DESC;

-- ---------- Parte B.4: Tickets atrasados (> 7 días y no cerrados) ----------
SELECT t.Id, t.Title, t.Status, t.Priority, t.CreatedAt,
       CAST(julianday('now') - julianday(t.CreatedAt) AS INT) AS DiasAbierto
FROM Tickets t
WHERE t.Status <> 'Closed'
  AND t.CreatedAt < datetime('now','-7 day')
ORDER BY t.CreatedAt ASC;
