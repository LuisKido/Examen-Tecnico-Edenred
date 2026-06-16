/* =============================================================================
   Sección 3 — Parte A: Modelado lógico (SQL Server / T-SQL)
   Modelo: User (1) ──< Ticket (1) ──< Comment
           Ticket.CreatedBy  -> User
           Comment.CreatedBy -> User
   ============================================================================= */

IF OBJECT_ID('dbo.Comments', 'U') IS NOT NULL DROP TABLE dbo.Comments;
IF OBJECT_ID('dbo.Tickets',  'U') IS NOT NULL DROP TABLE dbo.Tickets;
IF OBJECT_ID('dbo.Users',    'U') IS NOT NULL DROP TABLE dbo.Users;
GO

-- -----------------------------------------------------------------------------
-- Users
-- -----------------------------------------------------------------------------
CREATE TABLE dbo.Users
(
    Id          UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_Users PRIMARY KEY
                                          CONSTRAINT DF_Users_Id DEFAULT NEWSEQUENTIALID(),
    Email       NVARCHAR(256) NOT NULL,
    DisplayName NVARCHAR(150) NOT NULL,
    CONSTRAINT UQ_Users_Email UNIQUE (Email)
);
GO

-- -----------------------------------------------------------------------------
-- Tickets
-- -----------------------------------------------------------------------------
CREATE TABLE dbo.Tickets
(
    Id          UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_Tickets PRIMARY KEY
                                          CONSTRAINT DF_Tickets_Id DEFAULT NEWSEQUENTIALID(),
    Title       NVARCHAR(120)  NOT NULL,
    Description NVARCHAR(2000) NOT NULL,
    Priority    NVARCHAR(20)   NOT NULL
                CONSTRAINT CK_Tickets_Priority CHECK (Priority IN ('Low','Medium','High','Critical')),
    Status      NVARCHAR(20)   NOT NULL
                CONSTRAINT CK_Tickets_Status CHECK (Status IN ('Open','InProgress','Resolved','Closed')),
    CreatedAt   DATETIME2(0)   NOT NULL CONSTRAINT DF_Tickets_CreatedAt DEFAULT SYSUTCDATETIME(),
    UpdatedAt   DATETIME2(0)   NOT NULL CONSTRAINT DF_Tickets_UpdatedAt DEFAULT SYSUTCDATETIME(),
    CreatedBy   UNIQUEIDENTIFIER NOT NULL,
    CONSTRAINT FK_Tickets_Users FOREIGN KEY (CreatedBy) REFERENCES dbo.Users (Id)
);
GO

-- -----------------------------------------------------------------------------
-- Comments
-- -----------------------------------------------------------------------------
CREATE TABLE dbo.Comments
(
    Id        UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_Comments PRIMARY KEY
                                        CONSTRAINT DF_Comments_Id DEFAULT NEWSEQUENTIALID(),
    TicketId  UNIQUEIDENTIFIER NOT NULL,
    [Text]    NVARCHAR(1000)   NOT NULL,
    CreatedAt DATETIME2(0)     NOT NULL CONSTRAINT DF_Comments_CreatedAt DEFAULT SYSUTCDATETIME(),
    CreatedBy UNIQUEIDENTIFIER NOT NULL,
    CONSTRAINT FK_Comments_Tickets FOREIGN KEY (TicketId) REFERENCES dbo.Tickets (Id) ON DELETE CASCADE,
    CONSTRAINT FK_Comments_Users   FOREIGN KEY (CreatedBy) REFERENCES dbo.Users (Id)
);
GO

-- -----------------------------------------------------------------------------
-- Índices (ver 03_performance.sql para la justificación)
-- -----------------------------------------------------------------------------
CREATE INDEX IX_Tickets_Status_Priority ON dbo.Tickets (Status, Priority) INCLUDE (Title, CreatedAt, CreatedBy);
CREATE INDEX IX_Tickets_CreatedBy_CreatedAt ON dbo.Tickets (CreatedBy, CreatedAt);
CREATE INDEX IX_Comments_TicketId ON dbo.Comments (TicketId);
GO

-- -----------------------------------------------------------------------------
-- Datos de ejemplo
-- -----------------------------------------------------------------------------
DECLARE @ana UNIQUEIDENTIFIER = NEWID();
DECLARE @luis UNIQUEIDENTIFIER = NEWID();
DECLARE @sop UNIQUEIDENTIFIER = NEWID();

INSERT INTO dbo.Users (Id, Email, DisplayName) VALUES
    (@ana,  'ana@corp.com',     'Ana Pérez'),
    (@luis, 'luis@corp.com',    'Luis Soto'),
    (@sop,  'soporte@corp.com', 'Mesa de Ayuda');

DECLARE @t1 UNIQUEIDENTIFIER = NEWID();
DECLARE @t2 UNIQUEIDENTIFIER = NEWID();
DECLARE @t3 UNIQUEIDENTIFIER = NEWID();

INSERT INTO dbo.Tickets (Id, Title, Description, Priority, Status, CreatedAt, UpdatedAt, CreatedBy) VALUES
    (@t1, 'No puedo acceder al portal de RRHH', 'El portal devuelve error 500 intermitente.', 'High',     'Open',       DATEADD(DAY, -15, SYSUTCDATETIME()), SYSUTCDATETIME(), @ana),
    (@t2, 'Solicitud de nuevo monitor',         'Segundo monitor para nuevo ingreso.',        'Low',      'InProgress', DATEADD(DAY,  -3, SYSUTCDATETIME()), SYSUTCDATETIME(), @luis),
    (@t3, 'Caída del servicio de facturación',  'Facturación electrónica no responde.',       'Critical', 'Resolved',   DATEADD(DAY,  -1, SYSUTCDATETIME()), SYSUTCDATETIME(), @ana);

INSERT INTO dbo.Comments (Id, TicketId, [Text], CreatedAt, CreatedBy) VALUES
    (NEWID(), @t1, 'Reproducido en QA, escalando a infraestructura.', SYSUTCDATETIME(), @luis),
    (NEWID(), @t1, 'Pendiente de respuesta del proveedor.',           SYSUTCDATETIME(), @sop),
    (NEWID(), @t3, 'Se reinició el pool de aplicaciones.',            SYSUTCDATETIME(), @luis);
GO
