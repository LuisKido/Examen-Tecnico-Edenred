/* =============================================================================
   Sección 3 — Crear la base de datos (SQL Server / SQL Express)
   Ejecutar PRIMERO, conectado al servidor (no a una base en particular).
   ============================================================================= */

IF DB_ID('HelpdeskDb') IS NULL
BEGIN
    CREATE DATABASE HelpdeskDb;
END
GO

USE HelpdeskDb;
GO

-- Luego ejecutar, en orden:
--   01_schema_sqlserver.sql    (DDL + datos de ejemplo)
--   02_queries_sqlserver.sql   (consultas Parte B)
--   03_performance.sql         (índices + validación Parte C)
