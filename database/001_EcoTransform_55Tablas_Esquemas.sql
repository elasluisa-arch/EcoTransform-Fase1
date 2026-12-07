/*
   EcoTransform - migracion de tablas existentes a esquemas funcionales
   y creacion de 34 tablas nuevas (21 visibles existentes + 34 nuevas = 55).

   Ejecutar en EcoTransformDB despues de respaldar la base. El script preserva
   las tablas existentes mediante ALTER SCHEMA TRANSFER; no elimina datos.
   Es idempotente: puede volver a ejecutarse despues de una ejecucion parcial.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;

/* 1. Crear esquemas del proyecto. */
IF SCHEMA_ID(N'seguridad') IS NULL EXEC(N'CREATE SCHEMA seguridad AUTHORIZATION dbo');
IF SCHEMA_ID(N'abastecimiento') IS NULL EXEC(N'CREATE SCHEMA abastecimiento AUTHORIZATION dbo');
IF SCHEMA_ID(N'catalogo') IS NULL EXEC(N'CREATE SCHEMA catalogo AUTHORIZATION dbo');
IF SCHEMA_ID(N'operaciones') IS NULL EXEC(N'CREATE SCHEMA operaciones AUTHORIZATION dbo');
IF SCHEMA_ID(N'inventario') IS NULL EXEC(N'CREATE SCHEMA inventario AUTHORIZATION dbo');
IF SCHEMA_ID(N'calidad') IS NULL EXEC(N'CREATE SCHEMA calidad AUTHORIZATION dbo');
IF SCHEMA_ID(N'fabricacion') IS NULL EXEC(N'CREATE SCHEMA fabricacion AUTHORIZATION dbo');
IF SCHEMA_ID(N'costos') IS NULL EXEC(N'CREATE SCHEMA costos AUTHORIZATION dbo');
IF SCHEMA_ID(N'simulacion') IS NULL EXEC(N'CREATE SCHEMA simulacion AUTHORIZATION dbo');
IF SCHEMA_ID(N'reportes') IS NULL EXEC(N'CREATE SCHEMA reportes AUTHORIZATION dbo');

DECLARE @ExistingTables TABLE
(
    SourceSchema sysname NOT NULL,
    TargetSchema sysname NOT NULL,
    TableName sysname NOT NULL
);

/* 2. Agrupar las 21 tablas que aparecen en la captura. */
INSERT INTO @ExistingTables (SourceSchema, TargetSchema, TableName) VALUES
    (N'dbo', N'seguridad', N'Organizaciones'),
    (N'dbo', N'seguridad', N'Permisos'),
    (N'dbo', N'seguridad', N'RefreshTokens'),
    (N'dbo', N'seguridad', N'Roles'),
    (N'dbo', N'seguridad', N'RolesPermisos'),
    (N'dbo', N'seguridad', N'UsuarioRoles'),
    (N'dbo', N'seguridad', N'Usuarios'),
    (N'dbo', N'abastecimiento', N'ContactosProveedor'),
    (N'dbo', N'abastecimiento', N'Proveedores'),
    (N'dbo', N'abastecimiento', N'Recepciones'),
    (N'dbo', N'catalogo', N'MateriasPrimas'),
    (N'dbo', N'catalogo', N'Productos'),
    (N'dbo', N'catalogo', N'ReglasClasificacion'),
    (N'dbo', N'operaciones', N'ClasificacionesLotes'),
    (N'dbo', N'operaciones', N'Lotes'),
    (N'dbo', N'inventario', N'MovimientosInventario'),
    (N'dbo', N'inventario', N'StocksInventario'),
    (N'dbo', N'calidad', N'CriteriosCalidad'),
    (N'dbo', N'fabricacion', N'RecetaEtapas'),
    (N'dbo', N'fabricacion', N'RecetaInsumos'),
    (N'dbo', N'fabricacion', N'Recetas');

BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @SourceSchema sysname;
    DECLARE @TargetSchema sysname;
    DECLARE @TableName sysname;
    DECLARE @Sql nvarchar(max);

    WHILE EXISTS (SELECT 1 FROM @ExistingTables)
    BEGIN
        SELECT TOP (1)
            @SourceSchema = SourceSchema,
            @TargetSchema = TargetSchema,
            @TableName = TableName
        FROM @ExistingTables
        ORDER BY TargetSchema, TableName;

        IF OBJECT_ID(QUOTENAME(@SourceSchema) + N'.' + QUOTENAME(@TableName), N'U') IS NOT NULL
           AND OBJECT_ID(QUOTENAME(@TargetSchema) + N'.' + QUOTENAME(@TableName), N'U') IS NOT NULL
        BEGIN
            DECLARE @DuplicateMessage nvarchar(2048) =
                N'La tabla existe tanto en dbo como en el esquema destino: '
                + QUOTENAME(@TableName) + N'. Revisar manualmente antes de migrar.';
            THROW 51001, @DuplicateMessage, 1;
        END;

        IF OBJECT_ID(QUOTENAME(@SourceSchema) + N'.' + QUOTENAME(@TableName), N'U') IS NOT NULL
        BEGIN
            SET @Sql = N'ALTER SCHEMA ' + QUOTENAME(@TargetSchema)
                + N' TRANSFER ' + QUOTENAME(@SourceSchema) + N'.' + QUOTENAME(@TableName) + N';';
            EXEC sys.sp_executesql @Sql;
        END
        ELSE IF OBJECT_ID(QUOTENAME(@TargetSchema) + N'.' + QUOTENAME(@TableName), N'U') IS NULL
        BEGIN
            DECLARE @MissingMessage nvarchar(2048) =
                N'No se encontro la tabla esperada ' + QUOTENAME(@SourceSchema)
                + N'.' + QUOTENAME(@TableName) + N'. La migracion se cancelo.';
            THROW 51002, @MissingMessage, 1;
        END;

        DELETE FROM @ExistingTables
        WHERE SourceSchema = @SourceSchema
          AND TargetSchema = @TargetSchema
          AND TableName = @TableName;
    END;

    /* 3. Crear 34 tablas normalizadas para completar los modulos de la propuesta. */

    IF OBJECT_ID(N'abastecimiento.RecepcionDetalles', N'U') IS NULL
    CREATE TABLE abastecimiento.RecepcionDetalles
    (
        RecepcionDetalleId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_RecepcionDetalles PRIMARY KEY,
        RecepcionId int NOT NULL,
        MateriaPrimaId int NOT NULL,
        PesoKg decimal(18,3) NOT NULL,
        Observacion nvarchar(300) NULL,
        FechaCreacionUtc datetime2(3) NOT NULL CONSTRAINT DF_RecepcionDetalles_Fecha DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_RecepcionDetalles_Recepciones FOREIGN KEY (RecepcionId)
            REFERENCES abastecimiento.Recepciones(RecepcionId),
        CONSTRAINT FK_RecepcionDetalles_MateriasPrimas FOREIGN KEY (MateriaPrimaId)
            REFERENCES catalogo.MateriasPrimas(MateriaPrimaId),
        CONSTRAINT CK_RecepcionDetalles_Peso CHECK (PesoKg > 0)
    );

    IF OBJECT_ID(N'abastecimiento.RecepcionEvidencias', N'U') IS NULL
    CREATE TABLE abastecimiento.RecepcionEvidencias
    (
        RecepcionEvidenciaId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_RecepcionEvidencias PRIMARY KEY,
        RecepcionId int NOT NULL,
        TipoEvidencia nvarchar(40) NOT NULL,
        Url nvarchar(500) NOT NULL,
        Descripcion nvarchar(300) NULL,
        FechaCreacionUtc datetime2(3) NOT NULL CONSTRAINT DF_RecepcionEvidencias_Fecha DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_RecepcionEvidencias_Recepciones FOREIGN KEY (RecepcionId)
            REFERENCES abastecimiento.Recepciones(RecepcionId)
    );

    IF OBJECT_ID(N'abastecimiento.ProveedorDocumentos', N'U') IS NULL
    CREATE TABLE abastecimiento.ProveedorDocumentos
    (
        ProveedorDocumentoId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ProveedorDocumentos PRIMARY KEY,
        ProveedorId int NOT NULL,
        TipoDocumento nvarchar(50) NOT NULL,
        NumeroDocumento nvarchar(80) NULL,
        Url nvarchar(500) NULL,
        FechaVigenciaUtc date NULL,
        Activo bit NOT NULL CONSTRAINT DF_ProveedorDocumentos_Activo DEFAULT (1),
        CONSTRAINT FK_ProveedorDocumentos_Proveedores FOREIGN KEY (ProveedorId)
            REFERENCES abastecimiento.Proveedores(ProveedorId)
    );

    IF OBJECT_ID(N'catalogo.MateriaPrimaAtributos', N'U') IS NULL
    CREATE TABLE catalogo.MateriaPrimaAtributos
    (
        MateriaPrimaAtributoId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_MateriaPrimaAtributos PRIMARY KEY,
        MateriaPrimaId int NOT NULL,
        Codigo nvarchar(80) NOT NULL,
        Nombre nvarchar(120) NOT NULL,
        Valor nvarchar(200) NULL,
        Unidad nvarchar(30) NULL,
        CONSTRAINT FK_MateriaPrimaAtributos_MateriasPrimas FOREIGN KEY (MateriaPrimaId)
            REFERENCES catalogo.MateriasPrimas(MateriaPrimaId),
        CONSTRAINT UQ_MateriaPrimaAtributos UNIQUE (MateriaPrimaId, Codigo)
    );

    IF OBJECT_ID(N'catalogo.CaracterizacionResiduos', N'U') IS NULL
    CREATE TABLE catalogo.CaracterizacionResiduos
    (
        CaracterizacionId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_CaracterizacionResiduos PRIMARY KEY,
        MateriaPrimaId int NOT NULL,
        CodigoMuestra nvarchar(60) NOT NULL,
        PurezaPct decimal(5,2) NULL,
        ContaminacionPct decimal(5,2) NULL,
        HumedadPct decimal(5,2) NULL,
        MetodoMedicion nvarchar(160) NULL,
        FechaMedicionUtc datetime2(3) NOT NULL CONSTRAINT DF_Caracterizacion_Fecha DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_Caracterizacion_MateriasPrimas FOREIGN KEY (MateriaPrimaId)
            REFERENCES catalogo.MateriasPrimas(MateriaPrimaId)
    );

    IF OBJECT_ID(N'catalogo.ProductoCategorias', N'U') IS NULL
    CREATE TABLE catalogo.ProductoCategorias
    (
        ProductoCategoriaId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ProductoCategorias PRIMARY KEY,
        Codigo nvarchar(40) NOT NULL CONSTRAINT UQ_ProductoCategorias_Codigo UNIQUE,
        Nombre nvarchar(100) NOT NULL,
        Descripcion nvarchar(300) NULL,
        Activa bit NOT NULL CONSTRAINT DF_ProductoCategorias_Activa DEFAULT (1)
    );

    IF OBJECT_ID(N'catalogo.ProductoVersiones', N'U') IS NULL
    CREATE TABLE catalogo.ProductoVersiones
    (
        ProductoVersionId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ProductoVersiones PRIMARY KEY,
        ProductoId int NOT NULL,
        Version int NOT NULL,
        Estado nvarchar(30) NOT NULL,
        DatosVersion nvarchar(max) NOT NULL,
        UsuarioId int NULL,
        FechaCreacionUtc datetime2(3) NOT NULL CONSTRAINT DF_ProductoVersiones_Fecha DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_ProductoVersiones_Productos FOREIGN KEY (ProductoId)
            REFERENCES catalogo.Productos(ProductoId),
        CONSTRAINT UQ_ProductoVersiones UNIQUE (ProductoId, Version),
        CONSTRAINT CK_ProductoVersiones_JSON CHECK (ISJSON(DatosVersion) = 1)
    );

    IF OBJECT_ID(N'catalogo.ProductoMateriales', N'U') IS NULL
    CREATE TABLE catalogo.ProductoMateriales
    (
        ProductoMaterialId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ProductoMateriales PRIMARY KEY,
        ProductoId int NOT NULL,
        MateriaPrimaId int NOT NULL,
        Porcentaje decimal(5,2) NOT NULL,
        EsPrincipal bit NOT NULL CONSTRAINT DF_ProductoMateriales_Principal DEFAULT (0),
        CONSTRAINT FK_ProductoMateriales_Productos FOREIGN KEY (ProductoId)
            REFERENCES catalogo.Productos(ProductoId),
        CONSTRAINT FK_ProductoMateriales_MateriasPrimas FOREIGN KEY (MateriaPrimaId)
            REFERENCES catalogo.MateriasPrimas(MateriaPrimaId),
        CONSTRAINT UQ_ProductoMateriales UNIQUE (ProductoId, MateriaPrimaId),
        CONSTRAINT CK_ProductoMateriales_Porcentaje CHECK (Porcentaje > 0 AND Porcentaje <= 100)
    );

    IF OBJECT_ID(N'operaciones.LoteEvidencias', N'U') IS NULL
    CREATE TABLE operaciones.LoteEvidencias
    (
        LoteEvidenciaId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_LoteEvidencias PRIMARY KEY,
        LoteId int NOT NULL,
        TipoEvidencia nvarchar(40) NOT NULL,
        Url nvarchar(500) NOT NULL,
        Descripcion nvarchar(300) NULL,
        FechaCreacionUtc datetime2(3) NOT NULL CONSTRAINT DF_LoteEvidencias_Fecha DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_LoteEvidencias_Lotes FOREIGN KEY (LoteId)
            REFERENCES operaciones.Lotes(LoteId)
    );

    IF OBJECT_ID(N'operaciones.LoteEventos', N'U') IS NULL
    CREATE TABLE operaciones.LoteEventos
    (
        LoteEventoId bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_LoteEventos PRIMARY KEY,
        LoteId int NOT NULL,
        CodigoEvento nvarchar(60) NOT NULL,
        Descripcion nvarchar(500) NULL,
        UsuarioId int NULL,
        FechaEventoUtc datetime2(3) NOT NULL CONSTRAINT DF_LoteEventos_Fecha DEFAULT SYSUTCDATETIME(),
        Datos nvarchar(max) NULL,
        CONSTRAINT FK_LoteEventos_Lotes FOREIGN KEY (LoteId)
            REFERENCES operaciones.Lotes(LoteId),
        CONSTRAINT CK_LoteEventos_JSON CHECK (Datos IS NULL OR ISJSON(Datos) = 1)
    );

    IF OBJECT_ID(N'operaciones.LoteSubproductos', N'U') IS NULL
    CREATE TABLE operaciones.LoteSubproductos
    (
        LoteSubproductoId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_LoteSubproductos PRIMARY KEY,
        LoteId int NOT NULL,
        Nombre nvarchar(120) NOT NULL,
        Tipo nvarchar(40) NOT NULL,
        MasaKg decimal(18,3) NOT NULL,
        Destino nvarchar(120) NULL,
        CONSTRAINT FK_LoteSubproductos_Lotes FOREIGN KEY (LoteId)
            REFERENCES operaciones.Lotes(LoteId),
        CONSTRAINT CK_LoteSubproductos_Masa CHECK (MasaKg >= 0)
    );

    IF OBJECT_ID(N'costos.RecursosProduccion', N'U') IS NULL
    CREATE TABLE costos.RecursosProduccion
    (
        RecursoId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_RecursosProduccion PRIMARY KEY,
        Codigo nvarchar(50) NOT NULL CONSTRAINT UQ_RecursosProduccion_Codigo UNIQUE,
        Nombre nvarchar(120) NOT NULL,
        Tipo nvarchar(40) NOT NULL,
        Unidad nvarchar(20) NOT NULL,
        Activo bit NOT NULL CONSTRAINT DF_RecursosProduccion_Activo DEFAULT (1)
    );

    IF OBJECT_ID(N'costos.TarifasRecursos', N'U') IS NULL
    CREATE TABLE costos.TarifasRecursos
    (
        TarifaRecursoId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_TarifasRecursos PRIMARY KEY,
        RecursoId int NOT NULL,
        CostoUnitario decimal(18,4) NOT NULL,
        Moneda char(3) NOT NULL CONSTRAINT DF_TarifasRecursos_Moneda DEFAULT ('USD'),
        VigenteDesdeUtc datetime2(3) NOT NULL,
        VigenteHastaUtc datetime2(3) NULL,
        CONSTRAINT FK_TarifasRecursos_Recursos FOREIGN KEY (RecursoId)
            REFERENCES costos.RecursosProduccion(RecursoId),
        CONSTRAINT CK_TarifasRecursos_Costo CHECK (CostoUnitario >= 0)
    );

    IF OBJECT_ID(N'fabricacion.OrdenesSimuladas', N'U') IS NULL
    CREATE TABLE fabricacion.OrdenesSimuladas
    (
        OrdenSimuladaId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_OrdenesSimuladas PRIMARY KEY,
        CodigoOrden nvarchar(50) NOT NULL CONSTRAINT UQ_OrdenesSimuladas_Codigo UNIQUE,
        ProductoId int NOT NULL,
        RecetaId int NOT NULL,
        OrganizacionId int NULL,
        CantidadObjetivo decimal(18,3) NOT NULL,
        Estado nvarchar(30) NOT NULL,
        FechaCreacionUtc datetime2(3) NOT NULL CONSTRAINT DF_OrdenesSimuladas_Fecha DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_OrdenesSimuladas_Productos FOREIGN KEY (ProductoId)
            REFERENCES catalogo.Productos(ProductoId),
        CONSTRAINT FK_OrdenesSimuladas_Recetas FOREIGN KEY (RecetaId)
            REFERENCES fabricacion.Recetas(RecetaId),
        CONSTRAINT CK_OrdenesSimuladas_Cantidad CHECK (CantidadObjetivo > 0)
    );

    IF OBJECT_ID(N'fabricacion.OrdenDetalles', N'U') IS NULL
    CREATE TABLE fabricacion.OrdenDetalles
    (
        OrdenDetalleId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_OrdenDetalles PRIMARY KEY,
        OrdenSimuladaId int NOT NULL,
        LoteId int NOT NULL,
        CantidadKg decimal(18,3) NOT NULL,
        CONSTRAINT FK_OrdenDetalles_Ordenes FOREIGN KEY (OrdenSimuladaId)
            REFERENCES fabricacion.OrdenesSimuladas(OrdenSimuladaId),
        CONSTRAINT FK_OrdenDetalles_Lotes FOREIGN KEY (LoteId)
            REFERENCES operaciones.Lotes(LoteId),
        CONSTRAINT CK_OrdenDetalles_Cantidad CHECK (CantidadKg > 0)
    );

    IF OBJECT_ID(N'fabricacion.OrdenRecursos', N'U') IS NULL
    CREATE TABLE fabricacion.OrdenRecursos
    (
        OrdenRecursoId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_OrdenRecursos PRIMARY KEY,
        OrdenSimuladaId int NOT NULL,
        RecursoId int NOT NULL,
        Cantidad decimal(18,4) NOT NULL,
        CostoEstimado decimal(18,4) NOT NULL,
        CONSTRAINT FK_OrdenRecursos_Ordenes FOREIGN KEY (OrdenSimuladaId)
            REFERENCES fabricacion.OrdenesSimuladas(OrdenSimuladaId),
        CONSTRAINT FK_OrdenRecursos_Recursos FOREIGN KEY (RecursoId)
            REFERENCES costos.RecursosProduccion(RecursoId),
        CONSTRAINT CK_OrdenRecursos_Cantidad CHECK (Cantidad >= 0)
    );

    IF OBJECT_ID(N'fabricacion.OrdenEstadosHistorial', N'U') IS NULL
    CREATE TABLE fabricacion.OrdenEstadosHistorial
    (
        OrdenEstadoHistorialId bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_OrdenEstadosHistorial PRIMARY KEY,
        OrdenSimuladaId int NOT NULL,
        EstadoAnterior nvarchar(30) NULL,
        EstadoNuevo nvarchar(30) NOT NULL,
        UsuarioId int NULL,
        FechaCambioUtc datetime2(3) NOT NULL CONSTRAINT DF_OrdenEstadosHistorial_Fecha DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_OrdenEstadosHistorial_Ordenes FOREIGN KEY (OrdenSimuladaId)
            REFERENCES fabricacion.OrdenesSimuladas(OrdenSimuladaId)
    );

    IF OBJECT_ID(N'costos.CostosProduccion', N'U') IS NULL
    CREATE TABLE costos.CostosProduccion
    (
        CostoProduccionId bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_CostosProduccion PRIMARY KEY,
        OrdenSimuladaId int NOT NULL,
        RecursoId int NULL,
        TipoCosto nvarchar(40) NOT NULL,
        Monto decimal(18,4) NOT NULL,
        Moneda char(3) NOT NULL CONSTRAINT DF_CostosProduccion_Moneda DEFAULT ('USD'),
        FechaRegistroUtc datetime2(3) NOT NULL CONSTRAINT DF_CostosProduccion_Fecha DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_CostosProduccion_Ordenes FOREIGN KEY (OrdenSimuladaId)
            REFERENCES fabricacion.OrdenesSimuladas(OrdenSimuladaId),
        CONSTRAINT FK_CostosProduccion_Recursos FOREIGN KEY (RecursoId)
            REFERENCES costos.RecursosProduccion(RecursoId),
        CONSTRAINT CK_CostosProduccion_Monto CHECK (Monto >= 0)
    );

    IF OBJECT_ID(N'inventario.ReservasInventario', N'U') IS NULL
    CREATE TABLE inventario.ReservasInventario
    (
        ReservaInventarioId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ReservasInventario PRIMARY KEY,
        LoteId int NOT NULL,
        OrdenSimuladaId int NULL,
        CantidadKg decimal(18,3) NOT NULL,
        Estado nvarchar(25) NOT NULL CONSTRAINT DF_ReservasInventario_Estado DEFAULT (N'ACTIVA'),
        FechaReservaUtc datetime2(3) NOT NULL CONSTRAINT DF_ReservasInventario_Fecha DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_ReservasInventario_Lotes FOREIGN KEY (LoteId)
            REFERENCES operaciones.Lotes(LoteId),
        CONSTRAINT FK_ReservasInventario_Ordenes FOREIGN KEY (OrdenSimuladaId)
            REFERENCES fabricacion.OrdenesSimuladas(OrdenSimuladaId),
        CONSTRAINT CK_ReservasInventario_Cantidad CHECK (CantidadKg > 0)
    );

    IF OBJECT_ID(N'inventario.AjustesInventario', N'U') IS NULL
    CREATE TABLE inventario.AjustesInventario
    (
        AjusteInventarioId bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_AjustesInventario PRIMARY KEY,
        LoteId int NOT NULL,
        CantidadKg decimal(18,3) NOT NULL,
        Motivo nvarchar(300) NOT NULL,
        UsuarioId int NULL,
        FechaAjusteUtc datetime2(3) NOT NULL CONSTRAINT DF_AjustesInventario_Fecha DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_AjustesInventario_Lotes FOREIGN KEY (LoteId)
            REFERENCES operaciones.Lotes(LoteId)
    );

    IF OBJECT_ID(N'inventario.ConteosInventario', N'U') IS NULL
    CREATE TABLE inventario.ConteosInventario
    (
        ConteoInventarioId bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_ConteosInventario PRIMARY KEY,
        LoteId int NOT NULL,
        SaldoSistemaKg decimal(18,3) NOT NULL,
        SaldoContadoKg decimal(18,3) NOT NULL,
        UsuarioId int NULL,
        FechaConteoUtc datetime2(3) NOT NULL CONSTRAINT DF_ConteosInventario_Fecha DEFAULT SYSUTCDATETIME(),
        Observacion nvarchar(300) NULL,
        CONSTRAINT FK_ConteosInventario_Lotes FOREIGN KEY (LoteId)
            REFERENCES operaciones.Lotes(LoteId)
    );

    IF OBJECT_ID(N'calidad.ControlesCalidad', N'U') IS NULL
    CREATE TABLE calidad.ControlesCalidad
    (
        ControlCalidadId bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_ControlesCalidad PRIMARY KEY,
        ProductoId int NULL,
        LoteId int NULL,
        Estado nvarchar(25) NOT NULL,
        ResultadoGlobal decimal(5,2) NULL,
        Observaciones nvarchar(500) NULL,
        UsuarioId int NULL,
        FechaControlUtc datetime2(3) NOT NULL CONSTRAINT DF_ControlesCalidad_Fecha DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_ControlesCalidad_Productos FOREIGN KEY (ProductoId)
            REFERENCES catalogo.Productos(ProductoId),
        CONSTRAINT FK_ControlesCalidad_Lotes FOREIGN KEY (LoteId)
            REFERENCES operaciones.Lotes(LoteId)
    );

    IF OBJECT_ID(N'calidad.MedicionesCalidad', N'U') IS NULL
    CREATE TABLE calidad.MedicionesCalidad
    (
        MedicionCalidadId bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_MedicionesCalidad PRIMARY KEY,
        ControlCalidadId bigint NOT NULL,
        CriterioCodigo nvarchar(80) NOT NULL,
        Valor decimal(18,4) NOT NULL,
        Unidad nvarchar(30) NULL,
        Cumple bit NOT NULL,
        Observacion nvarchar(300) NULL,
        CONSTRAINT FK_MedicionesCalidad_Controles FOREIGN KEY (ControlCalidadId)
            REFERENCES calidad.ControlesCalidad(ControlCalidadId)
    );

    IF OBJECT_ID(N'calidad.DefectosCalidad', N'U') IS NULL
    CREATE TABLE calidad.DefectosCalidad
    (
        DefectoCalidadId bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_DefectosCalidad PRIMARY KEY,
        ControlCalidadId bigint NOT NULL,
        Codigo nvarchar(50) NOT NULL,
        Descripcion nvarchar(300) NOT NULL,
        Severidad nvarchar(20) NOT NULL,
        Cantidad int NOT NULL CONSTRAINT DF_DefectosCalidad_Cantidad DEFAULT (1),
        CONSTRAINT FK_DefectosCalidad_Controles FOREIGN KEY (ControlCalidadId)
            REFERENCES calidad.ControlesCalidad(ControlCalidadId)
    );

    IF OBJECT_ID(N'simulacion.Simulaciones', N'U') IS NULL
    CREATE TABLE simulacion.Simulaciones
    (
        SimulacionId bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_Simulaciones PRIMARY KEY,
        LoteId int NULL,
        ProductoId int NULL,
        RecetaId int NULL,
        OrdenSimuladaId int NULL,
        Ruta nvarchar(30) NOT NULL,
        Estado nvarchar(25) NOT NULL,
        ParametrosEntrada nvarchar(max) NOT NULL,
        UsuarioId int NULL,
        FechaEjecucionUtc datetime2(3) NOT NULL CONSTRAINT DF_Simulaciones_Fecha DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_Simulaciones_Lotes FOREIGN KEY (LoteId) REFERENCES operaciones.Lotes(LoteId),
        CONSTRAINT FK_Simulaciones_Productos FOREIGN KEY (ProductoId) REFERENCES catalogo.Productos(ProductoId),
        CONSTRAINT FK_Simulaciones_Recetas FOREIGN KEY (RecetaId) REFERENCES fabricacion.Recetas(RecetaId),
        CONSTRAINT FK_Simulaciones_Ordenes FOREIGN KEY (OrdenSimuladaId)
            REFERENCES fabricacion.OrdenesSimuladas(OrdenSimuladaId),
        CONSTRAINT CK_Simulaciones_JSON CHECK (ISJSON(ParametrosEntrada) = 1)
    );

    IF OBJECT_ID(N'simulacion.SimulacionEtapas', N'U') IS NULL
    CREATE TABLE simulacion.SimulacionEtapas
    (
        SimulacionEtapaId bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_SimulacionEtapas PRIMARY KEY,
        SimulacionId bigint NOT NULL,
        Orden int NOT NULL,
        Nombre nvarchar(120) NOT NULL,
        MasaEntradaKg decimal(18,3) NULL,
        MasaSalidaKg decimal(18,3) NULL,
        DuracionMinutos decimal(12,2) NULL,
        DatosEtapa nvarchar(max) NULL,
        CONSTRAINT FK_SimulacionEtapas_Simulaciones FOREIGN KEY (SimulacionId)
            REFERENCES simulacion.Simulaciones(SimulacionId),
        CONSTRAINT UQ_SimulacionEtapas UNIQUE (SimulacionId, Orden),
        CONSTRAINT CK_SimulacionEtapas_JSON CHECK (DatosEtapa IS NULL OR ISJSON(DatosEtapa) = 1)
    );

    IF OBJECT_ID(N'simulacion.SimulacionInsumos', N'U') IS NULL
    CREATE TABLE simulacion.SimulacionInsumos
    (
        SimulacionInsumoId bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_SimulacionInsumos PRIMARY KEY,
        SimulacionId bigint NOT NULL,
        MateriaPrimaId int NOT NULL,
        CantidadKg decimal(18,3) NOT NULL,
        CostoEstimado decimal(18,4) NULL,
        CONSTRAINT FK_SimulacionInsumos_Simulaciones FOREIGN KEY (SimulacionId)
            REFERENCES simulacion.Simulaciones(SimulacionId),
        CONSTRAINT FK_SimulacionInsumos_Materias FOREIGN KEY (MateriaPrimaId)
            REFERENCES catalogo.MateriasPrimas(MateriaPrimaId),
        CONSTRAINT CK_SimulacionInsumos_Cantidad CHECK (CantidadKg >= 0)
    );

    IF OBJECT_ID(N'simulacion.EscenariosSimulacion', N'U') IS NULL
    CREATE TABLE simulacion.EscenariosSimulacion
    (
        EscenarioSimulacionId bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_EscenariosSimulacion PRIMARY KEY,
        SimulacionId bigint NOT NULL,
        Nombre nvarchar(120) NOT NULL,
        EsBase bit NOT NULL CONSTRAINT DF_EscenariosSimulacion_Base DEFAULT (0),
        Parametros nvarchar(max) NOT NULL,
        FechaCreacionUtc datetime2(3) NOT NULL CONSTRAINT DF_EscenariosSimulacion_Fecha DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_EscenariosSimulacion_Simulaciones FOREIGN KEY (SimulacionId)
            REFERENCES simulacion.Simulaciones(SimulacionId),
        CONSTRAINT CK_EscenariosSimulacion_JSON CHECK (ISJSON(Parametros) = 1)
    );

    IF OBJECT_ID(N'simulacion.ResultadosSimulacion', N'U') IS NULL
    CREATE TABLE simulacion.ResultadosSimulacion
    (
        ResultadoSimulacionId bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_ResultadosSimulacion PRIMARY KEY,
        SimulacionId bigint NOT NULL,
        EscenarioSimulacionId bigint NULL,
        MasaProductoKg decimal(18,3) NULL,
        UnidadesEstimadas int NULL,
        CostoTotal decimal(18,4) NULL,
        EnergiaKwh decimal(18,4) NULL,
        CalidadEstimada decimal(5,2) NULL,
        Advertencias nvarchar(max) NULL,
        CONSTRAINT FK_ResultadosSimulacion_Simulaciones FOREIGN KEY (SimulacionId)
            REFERENCES simulacion.Simulaciones(SimulacionId),
        CONSTRAINT FK_ResultadosSimulacion_Escenarios FOREIGN KEY (EscenarioSimulacionId)
            REFERENCES simulacion.EscenariosSimulacion(EscenarioSimulacionId)
    );

    IF OBJECT_ID(N'simulacion.Optimizaciones', N'U') IS NULL
    CREATE TABLE simulacion.Optimizaciones
    (
        OptimizacionId bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_Optimizaciones PRIMARY KEY,
        SimulacionId bigint NOT NULL,
        Objetivo nvarchar(40) NOT NULL,
        Restricciones nvarchar(max) NOT NULL,
        EscenarioSeleccionadoId bigint NULL,
        Estado nvarchar(25) NOT NULL,
        FechaEjecucionUtc datetime2(3) NOT NULL CONSTRAINT DF_Optimizaciones_Fecha DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_Optimizaciones_Simulaciones FOREIGN KEY (SimulacionId)
            REFERENCES simulacion.Simulaciones(SimulacionId),
        CONSTRAINT FK_Optimizaciones_Escenarios FOREIGN KEY (EscenarioSeleccionadoId)
            REFERENCES simulacion.EscenariosSimulacion(EscenarioSimulacionId),
        CONSTRAINT CK_Optimizaciones_JSON CHECK (ISJSON(Restricciones) = 1)
    );

    IF OBJECT_ID(N'simulacion.ComparacionesEscenarios', N'U') IS NULL
    CREATE TABLE simulacion.ComparacionesEscenarios
    (
        ComparacionEscenarioId bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_ComparacionesEscenarios PRIMARY KEY,
        EscenarioBaseId bigint NOT NULL,
        EscenarioComparadoId bigint NOT NULL,
        Diferencias nvarchar(max) NOT NULL,
        FechaComparacionUtc datetime2(3) NOT NULL CONSTRAINT DF_ComparacionesEscenarios_Fecha DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_Comparaciones_Base FOREIGN KEY (EscenarioBaseId)
            REFERENCES simulacion.EscenariosSimulacion(EscenarioSimulacionId),
        CONSTRAINT FK_Comparaciones_Comparado FOREIGN KEY (EscenarioComparadoId)
            REFERENCES simulacion.EscenariosSimulacion(EscenarioSimulacionId),
        CONSTRAINT CK_Comparaciones_JSON CHECK (ISJSON(Diferencias) = 1)
    );

    IF OBJECT_ID(N'reportes.ImpactoAmbiental', N'U') IS NULL
    CREATE TABLE reportes.ImpactoAmbiental
    (
        ImpactoAmbientalId bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_ImpactoAmbiental PRIMARY KEY,
        SimulacionId bigint NOT NULL,
        Indicador nvarchar(80) NOT NULL,
        Valor decimal(18,4) NOT NULL,
        Unidad nvarchar(30) NULL,
        Supuesto nvarchar(500) NULL,
        CONSTRAINT FK_ImpactoAmbiental_Simulaciones FOREIGN KEY (SimulacionId)
            REFERENCES simulacion.Simulaciones(SimulacionId)
    );

    IF OBJECT_ID(N'reportes.IndicadoresAmbientales', N'U') IS NULL
    CREATE TABLE reportes.IndicadoresAmbientales
    (
        IndicadorAmbientalId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_IndicadoresAmbientales PRIMARY KEY,
        Codigo nvarchar(60) NOT NULL CONSTRAINT UQ_IndicadoresAmbientales_Codigo UNIQUE,
        Nombre nvarchar(120) NOT NULL,
        Unidad nvarchar(30) NOT NULL,
        Descripcion nvarchar(400) NULL,
        Activo bit NOT NULL CONSTRAINT DF_IndicadoresAmbientales_Activo DEFAULT (1)
    );

    IF OBJECT_ID(N'reportes.Reportes', N'U') IS NULL
    CREATE TABLE reportes.Reportes
    (
        ReporteId bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_Reportes PRIMARY KEY,
        Codigo nvarchar(60) NOT NULL CONSTRAINT UQ_Reportes_Codigo UNIQUE,
        Tipo nvarchar(50) NOT NULL,
        Filtros nvarchar(max) NULL,
        Resultado nvarchar(max) NULL,
        UsuarioId int NULL,
        FechaGeneracionUtc datetime2(3) NOT NULL CONSTRAINT DF_Reportes_Fecha DEFAULT SYSUTCDATETIME(),
        CONSTRAINT CK_Reportes_Filtros_JSON CHECK (Filtros IS NULL OR ISJSON(Filtros) = 1),
        CONSTRAINT CK_Reportes_Resultado_JSON CHECK (Resultado IS NULL OR ISJSON(Resultado) = 1)
    );

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;

/* 4. Verificar cantidad y agrupacion. */
SELECT s.name AS Esquema, COUNT(t.object_id) AS CantidadTablas
FROM sys.schemas s
LEFT JOIN sys.tables t ON t.schema_id = s.schema_id
WHERE s.name IN (N'seguridad', N'abastecimiento', N'catalogo', N'operaciones',
                 N'inventario', N'calidad', N'fabricacion', N'costos',
                 N'simulacion', N'reportes')
GROUP BY s.name
ORDER BY s.name;

DECLARE @CantidadTablasProyecto int;
SELECT @CantidadTablasProyecto = COUNT(*)
FROM sys.tables t
JOIN sys.schemas s ON s.schema_id = t.schema_id
WHERE s.name IN (N'seguridad', N'abastecimiento', N'catalogo', N'operaciones',
                 N'inventario', N'calidad', N'fabricacion', N'costos',
                 N'simulacion', N'reportes');

SELECT @CantidadTablasProyecto AS TotalTablasProyecto;
IF @CantidadTablasProyecto < 55
    THROW 51003, N'La migracion termino con menos de 55 tablas en los esquemas del proyecto.', 1;


-- Created by GitHub Copilot in SSMS - review carefully before executing
SELECT
    LoteId,
    RecepcionId,
    MateriaPrimaId,
    CodigoLote,
    PesoInicialKg,
    PurezaObservadaPct,
    ContaminacionObservadaPct,
    EstadoClasificacion,
    FechaRegistroUtc
FROM operaciones.Lotes;