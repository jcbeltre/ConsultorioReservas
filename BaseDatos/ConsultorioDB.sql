/* =====================================================================
   SISTEMA DE RESERVAS - CONSULTORIO MÉDICO
   Script completo y reproducible (SQL Server 2016+)
   Crea: base de datos, tablas, restricciones, procedimientos y datos.
   Ejecutar completo en SSMS (F5). Se puede volver a ejecutar: borra y recrea.
   ===================================================================== */

USE master;
GO
IF DB_ID('ConsultorioDB') IS NOT NULL
BEGIN
    ALTER DATABASE ConsultorioDB SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE ConsultorioDB;
END
GO
CREATE DATABASE ConsultorioDB;
GO
USE ConsultorioDB;
GO

/* =========================== TABLAS =========================== */

CREATE TABLE dbo.Usuarios
(
    IdUsuario   INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Usuarios PRIMARY KEY,
    Nombre      NVARCHAR(100) NOT NULL,
    Correo      NVARCHAR(120) NOT NULL CONSTRAINT UQ_Usuarios_Correo UNIQUE,
    Contrasena  NVARCHAR(256) NOT NULL,                 -- hash SHA-256 (hex)
    Rol         NVARCHAR(20)  NOT NULL CONSTRAINT CK_Usuarios_Rol CHECK (Rol IN ('Administrador','Cliente')),
    Estado      BIT NOT NULL CONSTRAINT DF_Usuarios_Estado DEFAULT (1)
);
GO

CREATE TABLE dbo.Servicios
(
    IdServicio  INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Servicios PRIMARY KEY,
    Nombre      NVARCHAR(100) NOT NULL,
    Descripcion NVARCHAR(250) NULL,
    Precio      DECIMAL(10,2) NOT NULL CONSTRAINT CK_Servicios_Precio CHECK (Precio >= 0),
    Duracion    INT NOT NULL CONSTRAINT CK_Servicios_Duracion CHECK (Duracion > 0),   -- minutos
    Estado      BIT NOT NULL CONSTRAINT DF_Servicios_Estado DEFAULT (1)
);
GO

CREATE TABLE dbo.Reservas
(
    IdReserva   INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Reservas PRIMARY KEY,
    IdUsuario   INT NOT NULL CONSTRAINT FK_Reservas_Usuarios  REFERENCES dbo.Usuarios(IdUsuario),
    IdServicio  INT NOT NULL CONSTRAINT FK_Reservas_Servicios REFERENCES dbo.Servicios(IdServicio),
    FechaHora   DATETIME NOT NULL,
    Estado      NVARCHAR(20) NOT NULL CONSTRAINT DF_Reservas_Estado DEFAULT ('Confirmada')
                CONSTRAINT CK_Reservas_Estado CHECK (Estado IN ('Confirmada','Cancelada','Completada'))
);
GO

CREATE INDEX IX_Reservas_Servicio_Fecha ON dbo.Reservas(IdServicio, FechaHora) INCLUDE (Estado);
CREATE INDEX IX_Reservas_Usuario        ON dbo.Reservas(IdUsuario, FechaHora)  INCLUDE (Estado);
GO

/* ================== PROCEDIMIENTOS OBLIGATORIOS ================== */

/* Registra una reserva validando servicio activo, fecha futura y que no haya traslape.
   Errores controlados (THROW):
   50001 servicio inexistente/inactivo, 50002 fecha pasada, 50003 choque de horario del servicio,
   50004 usuario inexistente/inactivo, 50005 el paciente ya tiene otra cita en ese horario */
CREATE PROCEDURE dbo.sp_RegistrarReserva
    @IdUsuario  INT,
    @IdServicio INT,
    @FechaHora  DATETIME,
    @IdReserva  INT = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Duracion INT, @Fin DATETIME;

    SELECT @Duracion = Duracion FROM dbo.Servicios WHERE IdServicio = @IdServicio AND Estado = 1;
    IF @Duracion IS NULL
        THROW 50001, N'El servicio seleccionado no existe o está inactivo.', 1;

    IF NOT EXISTS (SELECT 1 FROM dbo.Usuarios WHERE IdUsuario = @IdUsuario AND Estado = 1)
        THROW 50004, N'El usuario no existe o está inactivo.', 1;

    IF @FechaHora <= GETDATE()
        THROW 50002, N'No se puede reservar en una fecha u hora pasada.', 1;

    SET @Fin = DATEADD(MINUTE, @Duracion, @FechaHora);

    BEGIN TRANSACTION;

    -- Traslape: inicioExistente < finNuevo  Y  finExistente > inicioNuevo
    IF EXISTS (SELECT 1
               FROM dbo.Reservas r WITH (UPDLOCK, HOLDLOCK)
               JOIN dbo.Servicios s ON s.IdServicio = r.IdServicio
               WHERE r.IdServicio = @IdServicio
                 AND r.Estado = 'Confirmada'
                 AND r.FechaHora < @Fin
                 AND DATEADD(MINUTE, s.Duracion, r.FechaHora) > @FechaHora)
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 50003, N'El horario seleccionado no está disponible para este servicio (choque con otra reserva).', 1;
    END

    IF EXISTS (SELECT 1
               FROM dbo.Reservas r WITH (UPDLOCK, HOLDLOCK)
               JOIN dbo.Servicios s ON s.IdServicio = r.IdServicio
               WHERE r.IdUsuario = @IdUsuario
                 AND r.Estado = 'Confirmada'
                 AND r.FechaHora < @Fin
                 AND DATEADD(MINUTE, s.Duracion, r.FechaHora) > @FechaHora)
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 50005, N'El paciente ya tiene otra cita que coincide con ese horario.', 1;
    END

    INSERT INTO dbo.Reservas (IdUsuario, IdServicio, FechaHora, Estado)
    VALUES (@IdUsuario, @IdServicio, @FechaHora, 'Confirmada');

    SET @IdReserva = CAST(SCOPE_IDENTITY() AS INT);

    COMMIT TRANSACTION;
END
GO

/* Cancela, completa o reprograma una reserva.
   Solo se modifican reservas Confirmadas. Al reprogramar revalida disponibilidad
   excluyendo la propia reserva (@IdReserva).
   Errores: 50010 no existe, 50011 no está confirmada, 50012 estado inválido,
            50002 fecha pasada, 50003 choque de servicio, 50005 choque del paciente, 50013 nada que cambiar */
CREATE PROCEDURE dbo.sp_ModificarReserva
    @IdReserva      INT,
    @NuevaFechaHora DATETIME     = NULL,
    @NuevoEstado    NVARCHAR(20) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @IdServicio INT, @IdUsuario INT, @EstadoActual NVARCHAR(20), @Duracion INT, @Fin DATETIME;

    SELECT @IdServicio = r.IdServicio, @IdUsuario = r.IdUsuario, @EstadoActual = r.Estado, @Duracion = s.Duracion
    FROM dbo.Reservas r JOIN dbo.Servicios s ON s.IdServicio = r.IdServicio
    WHERE r.IdReserva = @IdReserva;

    IF @EstadoActual IS NULL
        THROW 50010, N'La reserva indicada no existe.', 1;

    IF @EstadoActual <> 'Confirmada'
        THROW 50011, N'Solo se pueden modificar reservas en estado Confirmada.', 1;

    IF @NuevoEstado IS NOT NULL AND @NuevoEstado NOT IN ('Confirmada','Cancelada','Completada')
        THROW 50012, N'Estado no válido.', 1;

    IF @NuevaFechaHora IS NULL AND (@NuevoEstado IS NULL OR @NuevoEstado = 'Confirmada')
        THROW 50013, N'No se indicó ningún cambio para la reserva.', 1;

    BEGIN TRANSACTION;

    IF @NuevaFechaHora IS NOT NULL AND ISNULL(@NuevoEstado, 'Confirmada') = 'Confirmada'
    BEGIN
        IF @NuevaFechaHora <= GETDATE()
        BEGIN
            ROLLBACK TRANSACTION;
            THROW 50002, N'No se puede reprogramar a una fecha u hora pasada.', 1;
        END

        SET @Fin = DATEADD(MINUTE, @Duracion, @NuevaFechaHora);

        IF EXISTS (SELECT 1
                   FROM dbo.Reservas r WITH (UPDLOCK, HOLDLOCK)
                   JOIN dbo.Servicios s ON s.IdServicio = r.IdServicio
                   WHERE r.IdServicio = @IdServicio
                     AND r.IdReserva <> @IdReserva
                     AND r.Estado = 'Confirmada'
                     AND r.FechaHora < @Fin
                     AND DATEADD(MINUTE, s.Duracion, r.FechaHora) > @NuevaFechaHora)
        BEGIN
            ROLLBACK TRANSACTION;
            THROW 50003, N'El nuevo horario no está disponible para este servicio (choque con otra reserva).', 1;
        END

        IF EXISTS (SELECT 1
                   FROM dbo.Reservas r WITH (UPDLOCK, HOLDLOCK)
                   JOIN dbo.Servicios s ON s.IdServicio = r.IdServicio
                   WHERE r.IdUsuario = @IdUsuario
                     AND r.IdReserva <> @IdReserva
                     AND r.Estado = 'Confirmada'
                     AND r.FechaHora < @Fin
                     AND DATEADD(MINUTE, s.Duracion, r.FechaHora) > @NuevaFechaHora)
        BEGIN
            ROLLBACK TRANSACTION;
            THROW 50005, N'El paciente ya tiene otra cita que coincide con ese horario.', 1;
        END

        UPDATE dbo.Reservas SET FechaHora = @NuevaFechaHora WHERE IdReserva = @IdReserva;
    END
    ELSE
    BEGIN
        UPDATE dbo.Reservas SET Estado = @NuevoEstado WHERE IdReserva = @IdReserva;
    END

    COMMIT TRANSACTION;
END
GO

/* Reporte con JOIN Reservas-Usuarios-Servicios. NULL = todos. */
CREATE PROCEDURE dbo.sp_ReporteReservas
    @IdUsuario   INT          = NULL,
    @FechaInicio DATETIME,
    @FechaFin    DATETIME,
    @Estado      NVARCHAR(20) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT r.IdReserva, r.IdUsuario, u.Nombre AS Usuario, u.Correo,
           r.IdServicio, s.Nombre AS Servicio, s.Precio, s.Duracion,
           r.FechaHora, DATEADD(MINUTE, s.Duracion, r.FechaHora) AS FechaHoraFin,
           r.Estado
    FROM dbo.Reservas r
    JOIN dbo.Usuarios  u ON u.IdUsuario  = r.IdUsuario
    JOIN dbo.Servicios s ON s.IdServicio = r.IdServicio
    WHERE (@IdUsuario IS NULL OR r.IdUsuario = @IdUsuario)
      AND r.FechaHora >= @FechaInicio
      AND r.FechaHora <  DATEADD(DAY, 1, CAST(@FechaFin AS DATE))
      AND (@Estado IS NULL OR r.Estado = @Estado)
    ORDER BY r.FechaHora;
END
GO

/* ================== PROCEDIMIENTOS ADICIONALES ================== */

-- ---------- Usuarios ----------
CREATE PROCEDURE dbo.sp_Usuario_Login
    @Correo NVARCHAR(120),
    @Contrasena NVARCHAR(256)   -- hash
AS
BEGIN
    SET NOCOUNT ON;
    SELECT IdUsuario, Nombre, Correo, Rol, Estado
    FROM dbo.Usuarios
    WHERE Correo = @Correo AND Contrasena = @Contrasena;
END
GO

CREATE PROCEDURE dbo.sp_Usuario_Listar
    @Filtro NVARCHAR(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT IdUsuario, Nombre, Correo, Rol, Estado
    FROM dbo.Usuarios
    WHERE @Filtro IS NULL OR Nombre LIKE '%' + @Filtro + '%' OR Correo LIKE '%' + @Filtro + '%'
    ORDER BY Nombre;
END
GO

CREATE PROCEDURE dbo.sp_Usuario_ObtenerPorId
    @IdUsuario INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT IdUsuario, Nombre, Correo, Rol, Estado FROM dbo.Usuarios WHERE IdUsuario = @IdUsuario;
END
GO

CREATE PROCEDURE dbo.sp_Usuario_Insertar
    @Nombre NVARCHAR(100), @Correo NVARCHAR(120), @Contrasena NVARCHAR(256), @Rol NVARCHAR(20),
    @IdUsuario INT = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM dbo.Usuarios WHERE Correo = @Correo)
        THROW 50020, N'Ya existe un usuario registrado con ese correo.', 1;

    INSERT INTO dbo.Usuarios (Nombre, Correo, Contrasena, Rol, Estado)
    VALUES (@Nombre, @Correo, @Contrasena, @Rol, 1);
    SET @IdUsuario = CAST(SCOPE_IDENTITY() AS INT);
END
GO

/* @Contrasena NULL = conservar la actual */
CREATE PROCEDURE dbo.sp_Usuario_Actualizar
    @IdUsuario INT, @Nombre NVARCHAR(100), @Correo NVARCHAR(120), @Rol NVARCHAR(20),
    @Estado BIT, @Contrasena NVARCHAR(256) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM dbo.Usuarios WHERE Correo = @Correo AND IdUsuario <> @IdUsuario)
        THROW 50020, N'Ya existe otro usuario con ese correo.', 1;

    UPDATE dbo.Usuarios
    SET Nombre = @Nombre, Correo = @Correo, Rol = @Rol, Estado = @Estado,
        Contrasena = ISNULL(@Contrasena, Contrasena)
    WHERE IdUsuario = @IdUsuario;
END
GO

CREATE PROCEDURE dbo.sp_Usuario_CambiarEstado
    @IdUsuario INT, @Estado BIT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Usuarios SET Estado = @Estado WHERE IdUsuario = @IdUsuario;
END
GO

-- ---------- Servicios ----------
CREATE PROCEDURE dbo.sp_Servicio_Listar
    @SoloActivos BIT = 0,
    @Filtro NVARCHAR(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT IdServicio, Nombre, Descripcion, Precio, Duracion, Estado
    FROM dbo.Servicios
    WHERE (@SoloActivos = 0 OR Estado = 1)
      AND (@Filtro IS NULL OR Nombre LIKE '%' + @Filtro + '%' OR Descripcion LIKE '%' + @Filtro + '%')
    ORDER BY Nombre;
END
GO

CREATE PROCEDURE dbo.sp_Servicio_ObtenerPorId
    @IdServicio INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT IdServicio, Nombre, Descripcion, Precio, Duracion, Estado FROM dbo.Servicios WHERE IdServicio = @IdServicio;
END
GO

CREATE PROCEDURE dbo.sp_Servicio_Insertar
    @Nombre NVARCHAR(100), @Descripcion NVARCHAR(250), @Precio DECIMAL(10,2), @Duracion INT, @Estado BIT,
    @IdServicio INT = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO dbo.Servicios (Nombre, Descripcion, Precio, Duracion, Estado)
    VALUES (@Nombre, @Descripcion, @Precio, @Duracion, @Estado);
    SET @IdServicio = CAST(SCOPE_IDENTITY() AS INT);
END
GO

CREATE PROCEDURE dbo.sp_Servicio_Actualizar
    @IdServicio INT, @Nombre NVARCHAR(100), @Descripcion NVARCHAR(250), @Precio DECIMAL(10,2), @Duracion INT, @Estado BIT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Servicios
    SET Nombre = @Nombre, Descripcion = @Descripcion, Precio = @Precio, Duracion = @Duracion, Estado = @Estado
    WHERE IdServicio = @IdServicio;
END
GO

/* Borrado físico solo si no tiene reservas; si las tiene, se debe desactivar. */
CREATE PROCEDURE dbo.sp_Servicio_Eliminar
    @IdServicio INT
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM dbo.Reservas WHERE IdServicio = @IdServicio)
        THROW 50030, N'El servicio tiene reservas registradas. Desactívelo en lugar de eliminarlo.', 1;
    DELETE FROM dbo.Servicios WHERE IdServicio = @IdServicio;
END
GO

-- ---------- Reservas ----------
CREATE PROCEDURE dbo.sp_Reserva_Listar
    @IdUsuario INT = NULL,
    @Estado NVARCHAR(20) = NULL,
    @Filtro NVARCHAR(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT r.IdReserva, r.IdUsuario, u.Nombre AS Usuario, u.Correo,
           r.IdServicio, s.Nombre AS Servicio, s.Precio, s.Duracion,
           r.FechaHora, DATEADD(MINUTE, s.Duracion, r.FechaHora) AS FechaHoraFin, r.Estado
    FROM dbo.Reservas r
    JOIN dbo.Usuarios  u ON u.IdUsuario  = r.IdUsuario
    JOIN dbo.Servicios s ON s.IdServicio = r.IdServicio
    WHERE (@IdUsuario IS NULL OR r.IdUsuario = @IdUsuario)
      AND (@Estado IS NULL OR r.Estado = @Estado)
      AND (@Filtro IS NULL OR u.Nombre LIKE '%' + @Filtro + '%' OR s.Nombre LIKE '%' + @Filtro + '%')
    ORDER BY r.FechaHora DESC;
END
GO

CREATE PROCEDURE dbo.sp_Reserva_ObtenerPorId
    @IdReserva INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT r.IdReserva, r.IdUsuario, u.Nombre AS Usuario, u.Correo,
           r.IdServicio, s.Nombre AS Servicio, s.Precio, s.Duracion,
           r.FechaHora, DATEADD(MINUTE, s.Duracion, r.FechaHora) AS FechaHoraFin, r.Estado
    FROM dbo.Reservas r
    JOIN dbo.Usuarios  u ON u.IdUsuario  = r.IdUsuario
    JOIN dbo.Servicios s ON s.IdServicio = r.IdServicio
    WHERE r.IdReserva = @IdReserva;
END
GO

/* Devuelve las reservas confirmadas que chocarían con el rango solicitado (vacío = disponible).
   @IdReservaExcluir permite revalidar una reprogramación sin chocar consigo misma. */
CREATE PROCEDURE dbo.sp_VerificarDisponibilidad
    @IdServicio       INT,
    @FechaHora        DATETIME,
    @IdUsuario        INT = NULL,
    @IdReservaExcluir INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Duracion INT, @Fin DATETIME;
    SELECT @Duracion = Duracion FROM dbo.Servicios WHERE IdServicio = @IdServicio;
    SET @Fin = DATEADD(MINUTE, ISNULL(@Duracion, 0), @FechaHora);

    SELECT r.IdReserva, r.IdUsuario, u.Nombre AS Usuario, u.Correo,
           r.IdServicio, s.Nombre AS Servicio, s.Precio, s.Duracion,
           r.FechaHora, DATEADD(MINUTE, s.Duracion, r.FechaHora) AS FechaHoraFin, r.Estado
    FROM dbo.Reservas r
    JOIN dbo.Usuarios  u ON u.IdUsuario  = r.IdUsuario
    JOIN dbo.Servicios s ON s.IdServicio = r.IdServicio
    WHERE r.Estado = 'Confirmada'
      AND (@IdReservaExcluir IS NULL OR r.IdReserva <> @IdReservaExcluir)
      AND (r.IdServicio = @IdServicio OR (@IdUsuario IS NOT NULL AND r.IdUsuario = @IdUsuario))
      AND r.FechaHora < @Fin
      AND DATEADD(MINUTE, s.Duracion, r.FechaHora) > @FechaHora
    ORDER BY r.FechaHora;
END
GO

/* ============================ DATOS ============================ */
-- Contraseñas (hash SHA-256):  admin@consultorio.com -> Admin123*   |  clientes -> Cliente123*
INSERT INTO dbo.Usuarios (Nombre, Correo, Contrasena, Rol) VALUES
(N'Administrador General', N'admin@consultorio.com', N'0a5bc3e342432f1bad92ffd51b785343ec72906cdba6a26131060b008e786656', N'Administrador'),
(N'María Pérez',           N'maria@correo.com',      N'ff3317ed92af000942897760a1cdad0920e8f3fdb42f7d29a4e0c4843598a30c', N'Cliente'),
(N'José Martínez',         N'jose@correo.com',       N'ff3317ed92af000942897760a1cdad0920e8f3fdb42f7d29a4e0c4843598a30c', N'Cliente');

INSERT INTO dbo.Servicios (Nombre, Descripcion, Precio, Duracion, Estado) VALUES
(N'Consulta general',   N'Evaluación médica general y receta',          1500.00, 30, 1),
(N'Odontología',        N'Limpieza y revisión dental',                  2500.00, 60, 1),
(N'Pediatría',          N'Consulta para niños y control de crecimiento',1800.00, 30, 1),
(N'Cardiología',        N'Consulta con electrocardiograma',             3500.00, 45, 1),
(N'Dermatología',       N'Evaluación de piel (servicio temporalmente inactivo)', 2200.00, 30, 0);

-- Reservas de ejemplo para que los reportes tengan datos
INSERT INTO dbo.Reservas (IdUsuario, IdServicio, FechaHora, Estado) VALUES
(2, 1, DATEADD(HOUR, 9,  CAST(CAST(DATEADD(DAY,-10,GETDATE()) AS DATE) AS DATETIME)), 'Completada'),
(3, 2, DATEADD(HOUR, 10, CAST(CAST(DATEADD(DAY,-7, GETDATE()) AS DATE) AS DATETIME)), 'Completada'),
(2, 3, DATEADD(HOUR, 11, CAST(CAST(DATEADD(DAY,-5, GETDATE()) AS DATE) AS DATETIME)), 'Cancelada'),
(3, 1, DATEADD(HOUR, 15, CAST(CAST(DATEADD(DAY,-3, GETDATE()) AS DATE) AS DATETIME)), 'Completada'),
(2, 4, DATEADD(HOUR, 9,  CAST(CAST(DATEADD(DAY, 2, GETDATE()) AS DATE) AS DATETIME)), 'Confirmada'),
(3, 2, DATEADD(HOUR, 14, CAST(CAST(DATEADD(DAY, 3, GETDATE()) AS DATE) AS DATETIME)), 'Confirmada'),
(2, 1, DATEADD(HOUR, 16, CAST(CAST(DATEADD(DAY, 4, GETDATE()) AS DATE) AS DATETIME)), 'Cancelada');
GO

PRINT N'Base de datos ConsultorioDB creada correctamente.';
GO
