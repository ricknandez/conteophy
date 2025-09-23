-- Conteos (ALTA / LISTA / ACTIVAR)
-- A) Insert (devuelve el nuevo ID)
CREATE OR ALTER PROCEDURE usp_Conteos_Insert
  @ConteoFechaInicio datetime,
  @ConteoFechaFin    datetime,
  @Descripcion       varchar(200),
  @Activo            bit
AS
BEGIN
  SET NOCOUNT ON;
  IF (@Activo = 1) UPDATE GPI_Conteos SET Activo = 0;
  INSERT INTO GPI_Conteos(ConteoFechaInicio, ConteoFechaFin, Descripcion, Activo)
  OUTPUT INSERTED.ConteoID
  VALUES (@ConteoFechaInicio, @ConteoFechaFin, @Descripcion, @Activo);
END
GO

-- B) Update
CREATE OR ALTER PROCEDURE usp_Conteos_Update
  @ConteoID          int,
  @ConteoFechaInicio datetime,
  @ConteoFechaFin    datetime,
  @Descripcion       varchar(200),
  @Activo            bit
AS
BEGIN
  SET NOCOUNT ON;
  IF (@Activo = 1) UPDATE GPI_Conteos SET Activo = 0 WHERE ConteoID <> @ConteoID;
  UPDATE GPI_Conteos
     SET ConteoFechaInicio=@ConteoFechaInicio, ConteoFechaFin=@ConteoFechaFin,
         Descripcion=@Descripcion, Activo=@Activo
   WHERE ConteoID=@ConteoID;
END
GO

-- C) Listar
CREATE OR ALTER PROCEDURE usp_Conteos_List
AS
BEGIN
  SET NOCOUNT ON;
  SELECT ConteoID, ConteoFechaInicio, ConteoFechaFin, Descripcion, Activo
  FROM GPI_Conteos
  ORDER BY ConteoID DESC;
END
GO

-- D) Set Activo (+ regla único)
CREATE OR ALTER PROCEDURE usp_Conteos_SetActivo
  @ConteoID int,
  @Activo   bit
AS
BEGIN
  SET NOCOUNT ON;
  IF (@Activo=1)
  BEGIN
    UPDATE GPI_Conteos SET Activo=0 WHERE ConteoID<>@ConteoID;
    UPDATE GPI_Conteos SET Activo=1 WHERE ConteoID=@ConteoID;
  END
  ELSE
    UPDATE GPI_Conteos SET Activo=0 WHERE ConteoID=@ConteoID;
END
GO
------Resumen Físico (por Almacén/Localidad/Item/Lote)
CREATE OR ALTER PROCEDURE usp_Reporte_ConteoResumen
  @ConteoID int
AS
BEGIN
  SET NOCOUNT ON;

  SELECT
    f.Almacen, f.Localidad, f.Item, f.Lote,
    SUM(
      CASE
        WHEN NULLIF(LTRIM(RTRIM(f.Cantidad)),'') IS NULL THEN 0
        WHEN PATINDEX('%[^0-9\.,-]%', LTRIM(RTRIM(f.Cantidad))) > 0 THEN 0
        ELSE CAST(REPLACE(REPLACE(LTRIM(RTRIM(f.Cantidad)), '.', ''), ',', '.') AS DECIMAL(38,6))
      END
    ) AS CantidadFisica,
    COUNT(*) AS Registros
  FROM GPI_ConteoFisico f
  WHERE f.ConteoID=@ConteoID
  GROUP BY f.Almacen, f.Localidad, f.Item, f.Lote
  ORDER BY f.Almacen, f.Localidad, f.Item, f.Lote;
END
GO
----Físico vs Lógico (AE_ListarLotes) por Item+Lote (tu regla)
CREATE OR ALTER PROCEDURE usp_Reporte_FisicoVsAE_ItemLote
  @ConteoID int
AS
BEGIN
  SET NOCOUNT ON;

  WITH Fisico AS (
    SELECT f.Item, f.Lote,
           SUM(
             CASE
               WHEN NULLIF(LTRIM(RTRIM(f.Cantidad)),'') IS NULL THEN 0
               WHEN PATINDEX('%[^0-9\.,-]%', LTRIM(RTRIM(f.Cantidad))) > 0 THEN 0
               ELSE CAST(REPLACE(REPLACE(LTRIM(RTRIM(f.Cantidad)), '.', ''), ',', '.') AS DECIMAL(38,6))
             END
           ) AS CantidadFisica
    FROM GPI_ConteoFisico f
    WHERE f.ConteoID=@ConteoID
    GROUP BY f.Item, f.Lote
  ),
  AE AS (
    SELECT
      [ID Item]  COLLATE DATABASE_DEFAULT AS Item,
      [Lote]     COLLATE DATABASE_DEFAULT AS Lote,
      SUM(
        CASE
          WHEN NULLIF(LTRIM(RTRIM([Cantidad])),'') IS NULL THEN 0
          WHEN PATINDEX('%[^0-9\.,-]%', LTRIM(RTRIM([Cantidad]))) > 0 THEN 0
          ELSE CAST(REPLACE(REPLACE(LTRIM(RTRIM([Cantidad])), '.', ''), ',', '.') AS DECIMAL(38,6))
        END
      ) AS CantidadAE,
      MAX([Nombre Artículo]) AS NombreArticulo,
      MAX([U.M.])            AS UM
    FROM dbo.AE_ListarLotes
    GROUP BY [ID Item], [Lote]
  )
  SELECT
    COALESCE(F.Item, A.Item) AS Item,
    COALESCE(F.Lote, A.Lote) AS Lote,
    A.NombreArticulo, A.UM,
    ISNULL(F.CantidadFisica,0) AS CantidadFisica,
    ISNULL(A.CantidadAE,0)     AS CantidadAE,
    ISNULL(F.CantidadFisica,0) - ISNULL(A.CantidadAE,0) AS Diferencia,
    CASE
      WHEN ISNULL(F.CantidadFisica,0) = ISNULL(A.CantidadAE,0) THEN 'OK'
      WHEN ISNULL(F.CantidadFisica,0) < ISNULL(A.CantidadAE,0) THEN 'FALTANTE'
      ELSE 'SOBRANTE'
    END AS Estado
  FROM Fisico F
  FULL OUTER JOIN AE A
    ON F.Item = A.Item AND F.Lote = A.Lote
  ORDER BY Item, Lote;
END
GO
-----Hallazgos Localidad incorrecta
CREATE OR ALTER PROCEDURE usp_Reporte_Hallazgos_LocalidadIncorrecta
  @ConteoID int
AS
BEGIN
  SET NOCOUNT ON;

  WITH Fisico AS (
    SELECT f.Item, f.Almacen, f.Localidad, f.Lote,
           SUM(
             CASE
               WHEN NULLIF(LTRIM(RTRIM(f.Cantidad)),'') IS NULL THEN 0
               WHEN PATINDEX('%[^0-9\.,-]%', LTRIM(RTRIM(f.Cantidad))) > 0 THEN 0
               ELSE CAST(REPLACE(REPLACE(LTRIM(RTRIM(f.Cantidad)), '.', ''), ',', '.') AS DECIMAL(38,6))
             END
           ) AS CantidadFisica
    FROM GPI_ConteoFisico f
    WHERE f.ConteoID=@ConteoID
    GROUP BY f.Item, f.Almacen, f.Localidad, f.Lote
  ),
  AE AS (
    SELECT
      [ID Item]   COLLATE DATABASE_DEFAULT AS Item,
      [Almacén]   COLLATE DATABASE_DEFAULT AS Almacen,
      [Localidad] COLLATE DATABASE_DEFAULT AS Localidad,
      [Lote]      COLLATE DATABASE_DEFAULT AS Lote
    FROM dbo.AE_ListarLotes
    GROUP BY [ID Item], [Almacén], [Localidad], [Lote]
  )
  SELECT
    F.Almacen, F.Localidad, F.Item, F.Lote, F.CantidadFisica,
    CAST('Localidad incorrecta' AS nvarchar(50)) AS Detalle,
    CAST('HALLAZGO' AS nvarchar(20)) AS Estado
  FROM Fisico F
  WHERE NOT EXISTS (
    SELECT 1 FROM AE
    WHERE AE.Item=F.Item AND AE.Lote=F.Lote
      AND AE.Almacen=F.Almacen AND AE.Localidad=F.Localidad
  )
  ORDER BY F.Almacen, F.Localidad, F.Item, F.Lote;
END
GO
----
CREATE OR ALTER PROCEDURE usp_Reporte_Hallazgos_Capturados
  @ConteoID int
AS
BEGIN
  SET NOCOUNT ON;

  SELECT
    h.Almacen,
    h.Localidad,
    h.Item,
    h.Lote,
    CASE 
      WHEN NULLIF(LTRIM(RTRIM(h.Cantidad)),'') IS NULL THEN 0
      WHEN PATINDEX('%[^0-9\.,-]%', LTRIM(RTRIM(h.Cantidad))) > 0 THEN 0
      ELSE CAST(REPLACE(REPLACE(LTRIM(RTRIM(h.Cantidad)), '.', ''), ',', '.') AS DECIMAL(38,6))
    END AS Cantidad,
    h.Registro,
    h.UsuarioID,
    ISNULL(NULLIF(LTRIM(RTRIM(h.Detalle)),''),'HALLAZGO MANUAL') AS Detalle,
    CAST('HALLAZGO' AS nvarchar(20)) AS Estado
  FROM GPI_ConteoFisHallazgo h
  WHERE h.ConteoID = @ConteoID
  ORDER BY h.Almacen, h.Localidad, h.Item, h.Lote, h.Registro;
END
GO
---------------
CREATE OR ALTER PROCEDURE usp_Reporte_Hallazgos_Detectados
  @ConteoID int
AS
BEGIN
  SET NOCOUNT ON;

  WITH Fisico AS (
    SELECT
      UPPER(LTRIM(RTRIM(f.Item)))      COLLATE DATABASE_DEFAULT AS Item,
      UPPER(LTRIM(RTRIM(f.Almacen)))   COLLATE DATABASE_DEFAULT AS Almacen,
      UPPER(LTRIM(RTRIM(f.Localidad))) COLLATE DATABASE_DEFAULT AS Localidad,
      UPPER(LTRIM(RTRIM(f.Lote)))      COLLATE DATABASE_DEFAULT AS Lote,
      SUM(
        CASE 
          WHEN NULLIF(LTRIM(RTRIM(f.Cantidad)),'') IS NULL THEN 0
          WHEN PATINDEX('%[^0-9\.,-]%', LTRIM(RTRIM(f.Cantidad))) > 0 THEN 0
          ELSE CAST(REPLACE(REPLACE(LTRIM(RTRIM(f.Cantidad)), '.', ''), ',', '.') AS DECIMAL(38,6))
        END
      ) AS CantidadFisica
    FROM GPI_ConteoFisico f
    WHERE f.ConteoID = @ConteoID
    GROUP BY UPPER(LTRIM(RTRIM(f.Item))), UPPER(LTRIM(RTRIM(f.Almacen))), 
             UPPER(LTRIM(RTRIM(f.Localidad))), UPPER(LTRIM(RTRIM(f.Lote)))
  ),
  AE AS (
    SELECT
      UPPER(LTRIM(RTRIM([ID Item])))   COLLATE DATABASE_DEFAULT AS Item,
      UPPER(LTRIM(RTRIM([Almacén])))   COLLATE DATABASE_DEFAULT AS Almacen,
      UPPER(LTRIM(RTRIM([Localidad]))) COLLATE DATABASE_DEFAULT AS Localidad,
      UPPER(LTRIM(RTRIM([Lote])))      COLLATE DATABASE_DEFAULT AS Lote
    FROM dbo.AE_ListarLotes
    GROUP BY UPPER(LTRIM(RTRIM([ID Item]))),
             UPPER(LTRIM(RTRIM([Almacén]))),
             UPPER(LTRIM(RTRIM([Localidad]))),
             UPPER(LTRIM(RTRIM([Lote])))
  )
  SELECT
    F.Almacen, F.Localidad, F.Item, F.Lote, F.CantidadFisica AS Cantidad,
    CAST(NULL AS datetime) AS Registro,
    CAST(NULL AS nvarchar(50)) AS UsuarioID,
    CAST('Localidad incorrecta' AS nvarchar(50)) AS Detalle,
    CAST('HALLAZGO' AS nvarchar(20)) AS Estado
  FROM Fisico F
  WHERE NOT EXISTS (
    SELECT 1 FROM AE
    WHERE AE.Item=F.Item AND AE.Lote=F.Lote
      AND AE.Almacen=F.Almacen AND AE.Localidad=F.Localidad
  )
  ORDER BY F.Almacen, F.Localidad, F.Item, F.Lote;
END
GO
----eror---
CREATE OR ALTER PROCEDURE dbo.usp_Reporte_Hallazgos_Union
  @ConteoID INT
AS
BEGIN
  SET NOCOUNT ON;

  CREATE TABLE #Hallazgos (
    Almacen   nvarchar(100) NULL,
    Localidad nvarchar(100) NULL,
    Item      nvarchar(200) NULL,
    Lote      nvarchar(200) NULL,
    Cantidad  decimal(38,6) NULL,
    Registro  datetime NULL,
    UsuarioID nvarchar(50) NULL,
    Detalle   nvarchar(200) NULL,
    Estado    nvarchar(20) NOT NULL
  );

  INSERT INTO #Hallazgos (Almacen,Localidad,Item,Lote,Cantidad,Registro,UsuarioID,Detalle,Estado)
  EXEC dbo.usp_Reporte_Hallazgos_Capturados @ConteoID=@ConteoID;

  INSERT INTO #Hallazgos (Almacen,Localidad,Item,Lote,Cantidad,Registro,UsuarioID,Detalle,Estado)
  EXEC dbo.usp_Reporte_Hallazgos_Detectados @ConteoID=@ConteoID;

  SELECT * FROM #Hallazgos;
END
GO


---
CREATE OR ALTER PROCEDURE usp_Reporte_FisicoVsAE_ItemLote
  @ConteoID int
AS
BEGIN
  SET NOCOUNT ON;

  WITH Fisico AS (
    SELECT 
      UPPER(LTRIM(RTRIM(f.Item))) COLLATE DATABASE_DEFAULT AS Item,
      UPPER(LTRIM(RTRIM(f.Lote))) COLLATE DATABASE_DEFAULT AS Lote,
      SUM(
        CASE 
          WHEN NULLIF(LTRIM(RTRIM(f.Cantidad)),'') IS NULL THEN 0
          WHEN PATINDEX('%[^0-9\.,-]%', LTRIM(RTRIM(f.Cantidad))) > 0 THEN 0
          ELSE CAST(REPLACE(REPLACE(LTRIM(RTRIM(f.Cantidad)), '.', ''), ',', '.') AS DECIMAL(38,6))
        END
      ) AS CantidadFisica
    FROM GPI_ConteoFisico f
    WHERE f.ConteoID = @ConteoID
    GROUP BY UPPER(LTRIM(RTRIM(f.Item))), UPPER(LTRIM(RTRIM(f.Lote)))
  ),
  AE AS (
    SELECT
      UPPER(LTRIM(RTRIM([ID Item]))) COLLATE DATABASE_DEFAULT AS Item,
      UPPER(LTRIM(RTRIM([Lote])))    COLLATE DATABASE_DEFAULT AS Lote,
      SUM(
        CASE 
          WHEN NULLIF(LTRIM(RTRIM([Cantidad])),'') IS NULL THEN 0
          WHEN PATINDEX('%[^0-9\.,-]%', LTRIM(RTRIM([Cantidad]))) > 0 THEN 0
          ELSE CAST(REPLACE(REPLACE(LTRIM(RTRIM([Cantidad])), '.', ''), ',', '.') AS DECIMAL(38,6))
        END
      ) AS CantidadAE,
      MAX([Nombre Artículo]) AS NombreArticulo,
      MAX([U.M.])            AS UM
    FROM dbo.AE_ListarLotes
    GROUP BY UPPER(LTRIM(RTRIM([ID Item]))), UPPER(LTRIM(RTRIM([Lote])))
  )
  SELECT
    COALESCE(F.Item, A.Item) AS Item,
    COALESCE(F.Lote, A.Lote) AS Lote,
    A.NombreArticulo, A.UM,
    ISNULL(F.CantidadFisica, 0) AS CantidadFisica,
    ISNULL(A.CantidadAE,   0)   AS CantidadAE,
    ISNULL(F.CantidadFisica, 0) - ISNULL(A.CantidadAE, 0) AS Diferencia,
    CASE
      WHEN ISNULL(F.CantidadFisica,0) = ISNULL(A.CantidadAE,0) THEN 'OK'
      WHEN ISNULL(F.CantidadFisica,0) < ISNULL(A.CantidadAE,0) THEN 'FALTANTE'
      ELSE 'SOBRANTE'
    END AS Estado
  FROM Fisico F
  FULL OUTER JOIN AE A
    ON F.Item = A.Item AND F.Lote = A.Lote
  ORDER BY Item, Lote;
END
GO
-----
CREATE OR ALTER PROCEDURE dbo.usp_Reporte_FisicoVsAE_ItemLote_AsOf
  @ConteoID INT,
  @AsOf     VARCHAR(10) = 'FIN'  -- 'INICIO' o 'FIN'
AS
BEGIN
  SET NOCOUNT ON;

  DECLARE @Ini DATETIME, @Fin DATETIME, @Corte DATETIME;
  SELECT @Ini = ConteoFechaInicio, @Fin = ConteoFechaFin
  FROM GPI_Conteos WHERE ConteoID = @ConteoID;

  SET @AsOf = UPPER(LTRIM(RTRIM(COALESCE(@AsOf,'FIN'))));
  SET @Corte = CASE WHEN @AsOf='INICIO' THEN @Ini ELSE @Fin END;

  WITH Fisico AS (
    SELECT UPPER(LTRIM(RTRIM(Item))) AS Item,
           UPPER(LTRIM(RTRIM(Lote))) AS Lote,
           SUM(CASE WHEN NULLIF(LTRIM(RTRIM(Cantidad)),'') IS NULL THEN 0
                    WHEN PATINDEX('%[^0-9\.,-]%', LTRIM(RTRIM(Cantidad))) > 0 THEN 0
                    ELSE CAST(REPLACE(REPLACE(LTRIM(RTRIM(Cantidad)),'.',''),',','.') AS DECIMAL(38,6))
               END) AS CantidadFisica
    FROM GPI_ConteoFisico
    WHERE ConteoID=@ConteoID
    GROUP BY UPPER(LTRIM(RTRIM(Item))), UPPER(LTRIM(RTRIM(Lote)))
  ),
  AE AS (
    SELECT UPPER(LTRIM(RTRIM([ID Item]))) AS Item,
           UPPER(LTRIM(RTRIM([Lote])))    AS Lote,
           SUM(CASE WHEN NULLIF(LTRIM(RTRIM([Cantidad])),'') IS NULL THEN 0
                    WHEN PATINDEX('%[^0-9\.,-]%', LTRIM(RTRIM([Cantidad]))) > 0 THEN 0
                    ELSE CAST(REPLACE(REPLACE(LTRIM(RTRIM([Cantidad])),'.',''),',','.') AS DECIMAL(38,6))
               END) AS CantidadAE,
           MAX([Nombre Artículo]) AS NombreArticulo,
           MAX([U.M.])            AS UM
    FROM dbo.AE_ListarLotes
    WHERE [Fecha] IS NULL OR [Fecha] <= @Corte
    GROUP BY UPPER(LTRIM(RTRIM([ID Item]))), UPPER(LTRIM(RTRIM([Lote])))
  )
  SELECT
    COALESCE(F.Item, A.Item) AS Item,
    COALESCE(F.Lote, A.Lote) AS Lote,
    A.NombreArticulo, A.UM,
    ISNULL(F.CantidadFisica,0) AS CantidadFisica,
    ISNULL(A.CantidadAE,0)     AS CantidadAE,
    ISNULL(F.CantidadFisica,0) - ISNULL(A.CantidadAE,0) AS Diferencia,
    CASE
      WHEN ISNULL(F.CantidadFisica,0) = ISNULL(A.CantidadAE,0) THEN 'OK'
      WHEN ISNULL(F.CantidadFisica,0) < ISNULL(A.CantidadAE,0) THEN 'FALTANTE'
      ELSE 'SOBRANTE'
    END AS Estado
  FROM Fisico F
  FULL OUTER JOIN AE A
    ON F.Item = A.Item AND F.Lote = A.Lote
  ORDER BY
    CASE 
      WHEN ISNULL(F.CantidadFisica,0) = ISNULL(A.CantidadAE,0) THEN 1   -- OK primero
      WHEN ISNULL(F.CantidadFisica,0) < ISNULL(A.CantidadAE,0) THEN 3   -- FALTANTE después
      ELSE 4                                                            -- SOBRANTE al final
    END,
    Item, Lote;
END
GO

--------------------------------
CREATE OR ALTER PROCEDURE dbo.usp_Reporte_Consolidado_ItemLote_AsOf
  @ConteoID INT,
  @AsOf     VARCHAR(10) = 'FIN'
AS
BEGIN
  SET NOCOUNT ON;

  -- 1) Traer Físico vs Lógico a #FvL (estructura DEBE coincidir con el SP)
  CREATE TABLE #FvL(
    Item            nvarchar(200),
    Lote            nvarchar(200),
    NombreArticulo  nvarchar(200) NULL,
    UM              nvarchar(50)  NULL,
    CantidadFisica  decimal(38,6) NULL,
    CantidadAE      decimal(38,6) NULL,
    Diferencia      decimal(38,6) NULL,
    Estado          nvarchar(20)  NOT NULL
  );

  INSERT INTO #FvL
  EXEC dbo.usp_Reporte_FisicoVsAE_ItemLote_AsOf @ConteoID=@ConteoID, @AsOf=@AsOf;

  -- 2) Traer Hallazgos a #Hall (sin usar usp_Reporte_Hallazgos_Union)
  CREATE TABLE #Hall(
    Almacen   nvarchar(100),
    Localidad nvarchar(100),
    Item      nvarchar(200),
    Lote      nvarchar(200),
    Cantidad  decimal(38,6) NULL,
    Registro  datetime NULL,
    UsuarioID nvarchar(50) NULL,
    Detalle   nvarchar(200) NULL,
    Estado    nvarchar(20)  NOT NULL
  );

  INSERT INTO #Hall
  EXEC dbo.usp_Reporte_Hallazgos_Capturados @ConteoID=@ConteoID;

  INSERT INTO #Hall
  EXEC dbo.usp_Reporte_Hallazgos_Detectados @ConteoID=@ConteoID;

  -- 3) Proyección unificada y orden: OK → HALLAZGO → FALTANTE → SOBRANTE
  SELECT 
    1 AS OrdenEstado,                  -- OK arriba
    F.Estado,
    F.Item, F.Lote, F.NombreArticulo, F.UM,
    F.CantidadFisica, F.CantidadAE, F.Diferencia,
    CAST(NULL AS nvarchar(100)) AS Almacen,
    CAST(NULL AS nvarchar(100)) AS Localidad,
    CAST(NULL AS nvarchar(200)) AS Detalle,
    CAST(NULL AS nvarchar(12))  AS Fuente
  FROM #FvL F
  WHERE F.Estado = 'OK'

  UNION ALL

  SELECT 
    2 AS OrdenEstado,                  -- HALLAZGO después (gris)
    H.Estado,
    H.Item, H.Lote, 
    CAST(NULL AS nvarchar(200)) AS NombreArticulo,
    CAST(NULL AS nvarchar(50))  AS UM,
    H.Cantidad AS CantidadFisica,
    CAST(NULL AS decimal(38,6)) AS CantidadAE,
    CAST(NULL AS decimal(38,6)) AS Diferencia,
    H.Almacen, H.Localidad, H.Detalle,
    CAST('HALLAZGO' AS nvarchar(12)) AS Fuente
  FROM #Hall H

  UNION ALL

  SELECT 
    3 AS OrdenEstado,                  -- FALTANTE
    F.Estado,
    F.Item, F.Lote, F.NombreArticulo, F.UM,
    F.CantidadFisica, F.CantidadAE, F.Diferencia,
    CAST(NULL AS nvarchar(100)),
    CAST(NULL AS nvarchar(100)),
    CAST(NULL AS nvarchar(200)),
    CAST(NULL AS nvarchar(12))
  FROM #FvL F
  WHERE F.Estado = 'FALTANTE'

  UNION ALL

  SELECT 
    4 AS OrdenEstado,                  -- SOBRANTE al final
    F.Estado,
    F.Item, F.Lote, F.NombreArticulo, F.UM,
    F.CantidadFisica, F.CantidadAE, F.Diferencia,
    CAST(NULL AS nvarchar(100)),
    CAST(NULL AS nvarchar(100)),
    CAST(NULL AS nvarchar(200)),
    CAST(NULL AS nvarchar(12))
  FROM #FvL F
  WHERE F.Estado = 'SOBRANTE'

  ORDER BY OrdenEstado, Item, Lote, Almacen, Localidad;
END
GO


---------------------------------
------------------------------diagnostik reviewerrr----------------------------------
--DECLARE @ConteoID INT = 1;

-- 1) Físico (del conteo)
SELECT UPPER(LTRIM(RTRIM(Item))) AS Item,
       UPPER(LTRIM(RTRIM(Lote))) AS Lote,
       SUM(CAST(REPLACE(REPLACE(LTRIM(RTRIM(Cantidad)),'.',''),',','.') AS DECIMAL(38,6))) AS CantidadFisica
FROM GPI_ConteoFisico
WHERE ConteoID = @ConteoID
GROUP BY UPPER(LTRIM(RTRIM(Item))), UPPER(LTRIM(RTRIM(Lote)))
ORDER BY Item, Lote;

-- 2) AE "as-of" FIN
DECLARE @Fin DATETIME = (SELECT ConteoFechaFin FROM GPI_Conteos WHERE ConteoID=@ConteoID);
SELECT UPPER(LTRIM(RTRIM([ID Item]))) AS Item,
       UPPER(LTRIM(RTRIM([Lote])))    AS Lote,
       SUM(CAST(REPLACE(REPLACE(LTRIM(RTRIM([Cantidad])),'.',''),',','.') AS DECIMAL(38,6))) AS CantidadAE
FROM dbo.AE_ListarLotes
WHERE [Fecha] IS NULL OR [Fecha] <= @Fin
GROUP BY UPPER(LTRIM(RTRIM([ID Item]))), UPPER(LTRIM(RTRIM([Lote])))
ORDER BY Item, Lote;
   
-- 1) Elige el ConteoID (opción A: toma el activo)
--DECLARE @ConteoID INT = (SELECT TOP 1 ConteoID FROM GPI_Conteos WHERE Activo = 1 ORDER BY ConteoID DESC);

-- (opción B: fija uno manual)
DECLARE @ConteoID INT = 2;  -- <-- pon aquí el que quieras probar

-- 2) Físico del conteo: Item + Lote
SELECT 
    UPPER(LTRIM(RTRIM(Item))) AS Item,
    UPPER(LTRIM(RTRIM(Lote))) AS Lote,
    SUM(
        CASE 
          WHEN NULLIF(LTRIM(RTRIM(Cantidad)),'') IS NULL THEN 0
          WHEN PATINDEX('%[^0-9\.,-]%', LTRIM(RTRIM(Cantidad))) > 0 THEN 0
          ELSE CAST(REPLACE(REPLACE(LTRIM(RTRIM(Cantidad)),'.',''),',','.') AS DECIMAL(38,6))
        END
    ) AS CantidadFisica
FROM GPI_ConteoFisico
WHERE ConteoID = @ConteoID
GROUP BY UPPER(LTRIM(RTRIM(Item))), UPPER(LTRIM(RTRIM(Lote)))
ORDER BY Item, Lote;




-- 1) Elige el ConteoID (mismo que arriba)
DECLARE @ConteoID INT = (SELECT TOP 1 ConteoID FROM GPI_Conteos WHERE Activo = 1 ORDER BY ConteoID DESC);
-- DECLARE @ConteoID INT = 1;

-- 2) Saca el corte temporal (FIN) para ese conteo
DECLARE @Fin DATETIME = (SELECT ConteoFechaFin FROM GPI_Conteos WHERE ConteoID = @ConteoID);

-- 3) AE agrupado Item + Lote, filtrado a <= @Fin
SELECT 
    UPPER(LTRIM(RTRIM([ID Item]))) AS Item,
    UPPER(LTRIM(RTRIM([Lote])))    AS Lote,
    SUM(
        CASE 
          WHEN NULLIF(LTRIM(RTRIM([Cantidad])),'') IS NULL THEN 0
          WHEN PATINDEX('%[^0-9\.,-]%', LTRIM(RTRIM([Cantidad]))) > 0 THEN 0
          ELSE CAST(REPLACE(REPLACE(LTRIM(RTRIM([Cantidad])),'.',''),',','.') AS DECIMAL(38,6))
        END
    ) AS CantidadAE
FROM dbo.AE_ListarLotes
WHERE [Fecha] IS NULL OR [Fecha] <= @Fin
GROUP BY UPPER(LTRIM(RTRIM([ID Item]))), UPPER(LTRIM(RTRIM([Lote])))
ORDER BY Item, Lote;




-- 1) Elige ConteoID y corte (FIN o INICIO)
DECLARE @ConteoID INT = (SELECT TOP 1 ConteoID FROM GPI_Conteos WHERE Activo = 1 ORDER BY ConteoID DESC);
-- DECLARE @ConteoID INT = 1;

DECLARE @Ini DATETIME, @Fin DATETIME, @Corte DATETIME, @AsOf VARCHAR(10) = 'FIN'; -- 'INICIO' o 'FIN'
SELECT @Ini = ConteoFechaInicio, @Fin = ConteoFechaFin FROM GPI_Conteos WHERE ConteoID=@ConteoID;
SET @Corte = CASE WHEN UPPER(@AsOf)='INICIO' THEN @Ini ELSE @Fin END;

WITH Fisico AS (
    SELECT 
      UPPER(LTRIM(RTRIM(Item))) AS Item,
      UPPER(LTRIM(RTRIM(Lote))) AS Lote,
      SUM(
        CASE 
          WHEN NULLIF(LTRIM(RTRIM(Cantidad)),'') IS NULL THEN 0
          WHEN PATINDEX('%[^0-9\.,-]%', LTRIM(RTRIM(Cantidad))) > 0 THEN 0
          ELSE CAST(REPLACE(REPLACE(LTRIM(RTRIM(Cantidad)),'.',''),',','.') AS DECIMAL(38,6))
        END
      ) AS CantidadFisica
    FROM GPI_ConteoFisico
    WHERE ConteoID=@ConteoID
    GROUP BY UPPER(LTRIM(RTRIM(Item))), UPPER(LTRIM(RTRIM(Lote)))
),
AE AS (
    SELECT
      UPPER(LTRIM(RTRIM([ID Item]))) AS Item,
      UPPER(LTRIM(RTRIM([Lote])))    AS Lote,
      SUM(
        CASE 
          WHEN NULLIF(LTRIM(RTRIM([Cantidad])),'') IS NULL THEN 0
          WHEN PATINDEX('%[^0-9\.,-]%', LTRIM(RTRIM([Cantidad]))) > 0 THEN 0
          ELSE CAST(REPLACE(REPLACE(LTRIM(RTRIM([Cantidad])),'.',''),',','.') AS DECIMAL(38,6))
        END
      ) AS CantidadAE
    FROM dbo.AE_ListarLotes
    WHERE [Fecha] IS NULL OR [Fecha] <= @Corte
    GROUP BY UPPER(LTRIM(RTRIM([ID Item]))), UPPER(LTRIM(RTRIM([Lote])))
)
SELECT
  COALESCE(F.Item, A.Item) AS Item,
  COALESCE(F.Lote, A.Lote) AS Lote,
  ISNULL(F.CantidadFisica,0) AS CantidadFisica,
  ISNULL(A.CantidadAE,0)     AS CantidadAE,
  ISNULL(F.CantidadFisica,0) - ISNULL(A.CantidadAE,0) AS Diferencia,
  CASE
    WHEN ISNULL(F.CantidadFisica,0) = ISNULL(A.CantidadAE,0) THEN 'OK'
    WHEN ISNULL(F.CantidadFisica,0) < ISNULL(A.CantidadAE,0) THEN 'FALTANTE'
    ELSE 'SOBRANTE'
  END AS Estado
FROM Fisico F
FULL OUTER JOIN AE A
  ON F.Item = A.Item AND F.Lote = A.Lote
ORDER BY Item, Lote;
-------------------------------------------------------------
-- 1) ¿Existe el SP exacto?
SELECT OBJECT_SCHEMA_NAME(object_id) AS Esquema, name
FROM sys.procedures
WHERE name = 'usp_Conteos_Crear';

-- 2) Si no aparece, créalo (copia/pega esta parte de tu .sql y ejecútala en la BD correcta)
CREATE OR ALTER PROCEDURE dbo.usp_Conteos_Crear
  @Descripcion varchar(200),
  @Activar bit = 1
AS
BEGIN
  SET NOCOUNT ON;
  IF (@Activar = 1) UPDATE GPI_Conteos SET Activo = 0;
  INSERT INTO GPI_Conteos (ConteoFechaInicio, ConteoFechaFin, Descripcion, Activo)
  OUTPUT INSERTED.ConteoID
  VALUES (GETDATE(), NULL, @Descripcion, CASE WHEN @Activar=1 THEN 1 ELSE 0 END);
END
GO

-- 3) Prueba directa
EXEC dbo.usp_Conteos_Crear @Descripcion='Prueba', @Activar=1;
-----------------------------------------------------------------------
--------------------------newers--------------------------
-- Crea conteo: Inicio = GETDATE(), Fin = NULL, opcional activar (default 1)
CREATE OR ALTER PROCEDURE dbo.usp_Conteos_Crear
  @Descripcion varchar(200),
  @Activar bit = 1
AS
BEGIN
  SET NOCOUNT ON;
  IF (@Activar = 1) UPDATE GPI_Conteos SET Activo = 0;
  INSERT INTO GPI_Conteos (ConteoFechaInicio, ConteoFechaFin, Descripcion, Activo)
  OUTPUT INSERTED.ConteoID
  VALUES (GETDATE(), NULL, @Descripcion, CASE WHEN @Activar=1 THEN 1 ELSE 0 END);
END
GO

-- Finaliza conteo: pone Fin si está NULL y desactiva
CREATE OR ALTER PROCEDURE dbo.usp_Conteos_Finalizar
  @ConteoID int
AS
BEGIN
  SET NOCOUNT ON;
  UPDATE GPI_Conteos
     SET ConteoFechaFin = ISNULL(ConteoFechaFin, GETDATE()),
         Activo = 0
   WHERE ConteoID = @ConteoID;
END
GO

-- Activar (regla: uno solo activo)
CREATE OR ALTER PROCEDURE dbo.usp_Conteos_SetActivo
  @ConteoID int,
  @Activo   bit
AS
BEGIN
  SET NOCOUNT ON;
  IF (@Activo=1)
  BEGIN
    UPDATE GPI_Conteos SET Activo=0 WHERE ConteoID<>@ConteoID;
    UPDATE GPI_Conteos SET Activo=1, ConteoFechaFin = ConteoFechaFin WHERE ConteoID=@ConteoID;
  END
  ELSE
    UPDATE GPI_Conteos SET Activo=0 WHERE ConteoID=@ConteoID;
END
GO

-- Listar
CREATE OR ALTER PROCEDURE dbo.usp_Conteos_List
AS
BEGIN
  SET NOCOUNT ON;
  SELECT ConteoID, ConteoFechaInicio, ConteoFechaFin, Descripcion, Activo
  FROM GPI_Conteos
  ORDER BY ConteoID DESC;
END
GO
-----newsp----///////////////////////////////////////////////////////////////////////////////////////////////////
-- Solo 1 activo a la vez (si no existe)
IF NOT EXISTS (
  SELECT 1 FROM sys.indexes 
  WHERE name = 'UX_GPI_Conteos_OnlyOneActive' 
    AND object_id = OBJECT_ID('dbo.GPI_Conteos')
)
CREATE UNIQUE INDEX UX_GPI_Conteos_OnlyOneActive
ON dbo.GPI_Conteos(Activo) WHERE Activo = 1;
GO

-- Crear: sin fechas; por defecto inactivo
CREATE OR ALTER PROCEDURE dbo.usp_Conteos_Crear
  @Descripcion varchar(200),
  @Activo bit = 0 -- normalmente 0 para que no registre fecha hasta activar
AS
BEGIN
  SET NOCOUNT ON;
  SET XACT_ABORT ON;

  BEGIN TRY
    BEGIN TRAN;

    IF (@Activo = 1)
      UPDATE dbo.GPI_Conteos SET Activo = 0 WHERE Activo = 1;

    DECLARE @NewID int;

    INSERT INTO dbo.GPI_Conteos (ConteoFechaInicio, ConteoFechaFin, Descripcion, Activo)
    VALUES (NULL, NULL, @Descripcion, @Activo);

    SET @NewID = SCOPE_IDENTITY();

    COMMIT TRAN;
    SELECT @NewID AS ConteoID;
  END TRY
  BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRAN;
    THROW;
  END CATCH
END
GO

-- Activar/Desactivar con control de fechas
-- @ReiniciarFechas: 1 si reactivas un conteo finalizado y quieres "nuevo ciclo"
sp_helptext usp_Conteos_Crear
usp_Conteos_Crear


CREATE OR ALTER PROCEDURE dbo.usp_Conteos_SetActivo
    @ConteoID INT,
    @Activo BIT,
    @ReiniciarFechas BIT = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRAN;

        IF (@Activo = 1)
        BEGIN
            -- Desactiva otros conteos activos
            UPDATE dbo.GPI_Conteos
            SET Activo = 0
            WHERE ConteoID <> @ConteoID AND Activo = 1;

            -- Si el conteo estaba finalizado
           IF EXISTS (
    SELECT 1
    FROM dbo.GPI_Conteos
    WHERE ConteoID = @ConteoID AND ConteoFechaFin IS NOT NULL
)
BEGIN
    IF (@ReiniciarFechas = 1)
    BEGIN
        UPDATE dbo.GPI_Conteos
        SET Activo = 1,
            ConteoFechaInicio = GETDATE(),
            ConteoFechaFin = NULL
        WHERE ConteoID = @ConteoID;
    END
    ELSE
    BEGIN
        -- no hacer nada; UI debe pedir confirmación
        -- vacío intencionalmente
    END
END
            ELSE
            BEGIN
                -- Si no tenía inicio, lo asigna
                UPDATE dbo.GPI_Conteos
                SET Activo = 1,
                    ConteoFechaInicio = COALESCE(ConteoFechaInicio, GETDATE())
                WHERE ConteoID = @ConteoID;
            END
        END
        ELSE
        BEGIN
            -- Desactiva sin tocar fechas
            UPDATE dbo.GPI_Conteos
            SET Activo = 0
            WHERE ConteoID = @ConteoID;
        END

        COMMIT TRAN;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRAN;
        THROW;
    END CATCH
END
GO

-////////tester//////////////-----------------
-- Revisa el nombre exacto de la columna (ojo con el posible typo)
EXEC sp_help 'dbo.GPI_Conteos';

-- Si la columna se llama correctamente:
ALTER TABLE dbo.GPI_Conteos
  ALTER COLUMN ConteoFechaInicio DATETIME NULL;

ALTER TABLE dbo.GPI_Conteos
  ALTER COLUMN ConteoFechaFin DATETIME NULL;


 -----------//////////////////////////////////////////////////////---////////////
 CREATE OR ALTER PROCEDURE dbo.usp_Reporte_FisicoVsAE_AlmLoc
  @ConteoID int
AS
BEGIN
  SET NOCOUNT ON;

  WITH Fisico AS (
    SELECT 
      UPPER(LTRIM(RTRIM(Item)))      AS Item,
      UPPER(LTRIM(RTRIM(Lote)))      AS Lote,
      UPPER(LTRIM(RTRIM(Almacen)))   AS Almacen,
      UPPER(LTRIM(RTRIM(Localidad))) AS Localidad,
      SUM(
        CASE WHEN NULLIF(LTRIM(RTRIM(Cantidad)),'') IS NULL THEN 0
             WHEN PATINDEX('%[^0-9\.,-]%', LTRIM(RTRIM(Cantidad))) > 0 THEN 0
             ELSE CAST(REPLACE(REPLACE(LTRIM(RTRIM(Cantidad)),'.',''),',','.') AS DECIMAL(38,6))
        END
      ) AS CantidadFisica
    FROM dbo.GPI_ConteoFisico
    WHERE ConteoID=@ConteoID
    GROUP BY UPPER(LTRIM(RTRIM(Item))), UPPER(LTRIM(RTRIM(Lote))),
             UPPER(LTRIM(RTRIM(Almacen))), UPPER(LTRIM(RTRIM(Localidad)))
  ),
  AE AS (
    SELECT
      UPPER(LTRIM(RTRIM([ID Item])))   AS Item,
      UPPER(LTRIM(RTRIM([Lote])))      AS Lote,
      UPPER(LTRIM(RTRIM([Almacén])))   AS Almacen,
      UPPER(LTRIM(RTRIM([Localidad]))) AS Localidad,
      SUM(
        CASE WHEN NULLIF(LTRIM(RTRIM([Cantidad])),'') IS NULL THEN 0
             WHEN PATINDEX('%[^0-9\.,-]%', LTRIM(RTRIM([Cantidad]))) > 0 THEN 0
             ELSE CAST(REPLACE(REPLACE(LTRIM(RTRIM([Cantidad])),'.',''),',','.') AS DECIMAL(38,6))
        END
      ) AS CantidadAE,
      MAX([Nombre Artículo]) AS NombreArticulo,
      MAX([U.M.])            AS UM
    FROM dbo.AE_ListarLotes
    GROUP BY UPPER(LTRIM(RTRIM([ID Item]))),
             UPPER(LTRIM(RTRIM([Lote]))),
             UPPER(LTRIM(RTRIM([Almacén]))),
             UPPER(LTRIM(RTRIM([Localidad])))
  )
  SELECT
    COALESCE(F.Item, A.Item)         AS Item,
    COALESCE(F.Lote, A.Lote)         AS Lote,
    COALESCE(A.NombreArticulo,'')    AS [Nombre Artículo],
    COALESCE(A.UM,'')                AS [U.M.],
    COALESCE(F.Almacen, A.Almacen)   AS [Almacén],
    COALESCE(F.Localidad, A.Localidad) AS [Localidad],
    ISNULL(F.CantidadFisica,0)       AS CantidadFisica,
    ISNULL(A.CantidadAE,0)           AS CantidadAE,
    ISNULL(F.CantidadFisica,0) - ISNULL(A.CantidadAE,0) AS Diferencia,
    CASE
      WHEN ISNULL(F.CantidadFisica,0) = ISNULL(A.CantidadAE,0) THEN 'OK'
      WHEN ISNULL(F.CantidadFisica,0) < ISNULL(A.CantidadAE,0) THEN 'FALTANTE'
      ELSE 'SOBRANTE'
    END AS Estado
  FROM Fisico F
  FULL OUTER JOIN AE A
    ON F.Item=A.Item AND F.Lote=A.Lote
   AND F.Almacen=A.Almacen AND F.Localidad=A.Localidad
  ORDER BY [Almacén],[Localidad],Item,Lote;
END
GO

 -----------//////////////////////////////////////////////////////---////////////

CREATE OR ALTER PROCEDURE dbo.usp_Reporte_FisicoVsAE_AlmLoc_AsOf
  @ConteoID INT,
  @AsOf     VARCHAR(10) = 'FIN'  -- 'INICIO' o 'FIN'
AS
BEGIN
  SET NOCOUNT ON;

  DECLARE @Ini DATETIME, @Fin DATETIME, @Corte DATETIME;
  SELECT @Ini = ConteoFechaInicio, @Fin = ConteoFechaFin
  FROM dbo.GPI_Conteos WHERE ConteoID=@ConteoID;

  SET @AsOf  = UPPER(LTRIM(RTRIM(COALESCE(@AsOf,'FIN'))));
  SET @Corte = CASE WHEN @AsOf='INICIO' THEN @Ini ELSE @Fin END;

  WITH Fisico AS (
    SELECT 
      UPPER(LTRIM(RTRIM(Item)))      AS Item,
      UPPER(LTRIM(RTRIM(Lote)))      AS Lote,
      UPPER(LTRIM(RTRIM(Almacen)))   AS Almacen,
      UPPER(LTRIM(RTRIM(Localidad))) AS Localidad,
      SUM(
        CASE WHEN NULLIF(LTRIM(RTRIM(Cantidad)),'') IS NULL THEN 0
             WHEN PATINDEX('%[^0-9\.,-]%', LTRIM(RTRIM(Cantidad))) > 0 THEN 0
             ELSE CAST(REPLACE(REPLACE(LTRIM(RTRIM(Cantidad)),'.',''),',','.') AS DECIMAL(38,6))
        END
      ) AS CantidadFisica
    FROM dbo.GPI_ConteoFisico
    WHERE ConteoID=@ConteoID
    GROUP BY UPPER(LTRIM(RTRIM(Item))), UPPER(LTRIM(RTRIM(Lote))),
             UPPER(LTRIM(RTRIM(Almacen))), UPPER(LTRIM(RTRIM(Localidad)))
  ),
  AE AS (
    SELECT
      UPPER(LTRIM(RTRIM([ID Item])))   AS Item,
      UPPER(LTRIM(RTRIM([Lote])))      AS Lote,
      UPPER(LTRIM(RTRIM([Almacén])))   AS Almacen,
      UPPER(LTRIM(RTRIM([Localidad]))) AS Localidad,
      SUM(
        CASE WHEN NULLIF(LTRIM(RTRIM([Cantidad])),'') IS NULL THEN 0
             WHEN PATINDEX('%[^0-9\.,-]%', LTRIM(RTRIM([Cantidad]))) > 0 THEN 0
             ELSE CAST(REPLACE(REPLACE(LTRIM(RTRIM([Cantidad])),'.',''),',','.') AS DECIMAL(38,6))
        END
      ) AS CantidadAE,
      MAX([Nombre Artículo]) AS NombreArticulo,
      MAX([U.M.])            AS UM
    FROM dbo.AE_ListarLotes
    WHERE (@Corte IS NULL) OR ([Fecha] IS NULL OR [Fecha] <= @Corte)
    GROUP BY UPPER(LTRIM(RTRIM([ID Item]))),
             UPPER(LTRIM(RTRIM([Lote]))),
             UPPER(LTRIM(RTRIM([Almacén]))),
             UPPER(LTRIM(RTRIM([Localidad])))
  )
  SELECT
    COALESCE(F.Item, A.Item)           AS Item,
    COALESCE(F.Lote, A.Lote)           AS Lote,
    COALESCE(A.NombreArticulo,'')      AS [Nombre Artículo],
    COALESCE(A.UM,'')                  AS [U.M.],
    COALESCE(F.Almacen, A.Almacen)     AS [Almacén],
    COALESCE(F.Localidad, A.Localidad) AS [Localidad],
    ISNULL(F.CantidadFisica,0)         AS CantidadFisica,
    ISNULL(A.CantidadAE,0)             AS CantidadAE,
    ISNULL(F.CantidadFisica,0) - ISNULL(A.CantidadAE,0) AS Diferencia,
    CASE
      WHEN ISNULL(F.CantidadFisica,0) = ISNULL(A.CantidadAE,0) THEN 'OK'
      WHEN ISNULL(F.CantidadFisica,0) < ISNULL(A.CantidadAE,0) THEN 'FALTANTE'
      ELSE 'SOBRANTE'
    END AS Estado
  FROM Fisico F
  FULL OUTER JOIN AE A
    ON F.Item=A.Item AND F.Lote=A.Lote
   AND F.Almacen=A.Almacen AND F.Localidad=A.Localidad
  ORDER BY [Almacén],[Localidad],Item,Lote;
END
GO
 -----------//////////////////////////////////////////////////////---////////////
CREATE OR ALTER PROCEDURE dbo.usp_Reporte_Consolidado_AlmLoc_Detallado_AsOf
  @ConteoID INT,
  @AsOf     VARCHAR(10) = 'FIN'  -- 'INICIO' o 'FIN'; si no hay fechas, se ignora el corte
AS
BEGIN
  SET NOCOUNT ON;

  DECLARE @Ini DATETIME, @Fin DATETIME, @Corte DATETIME;
  SELECT @Ini = ConteoFechaInicio, @Fin = ConteoFechaFin
  FROM dbo.GPI_Conteos WHERE ConteoID=@ConteoID;

  SET @AsOf  = UPPER(LTRIM(RTRIM(COALESCE(@AsOf,'FIN'))));
  SET @Corte = CASE WHEN @AsOf='INICIO' THEN @Ini ELSE @Fin END;

  /* ===== FÍSICO AGRUPADO (parseo numérico seguro sin TRY_CONVERT) ===== */
  ;WITH Fisico AS
  (
    SELECT
      UPPER(LTRIM(RTRIM(Item)))      AS Item,
      UPPER(LTRIM(RTRIM(Lote)))      AS Lote,
      UPPER(LTRIM(RTRIM(Almacen)))   AS Almacen,
      UPPER(LTRIM(RTRIM(Localidad))) AS Localidad,
      CAST(SUM(
        CASE
          WHEN Cantidad IS NULL THEN 0
          ELSE
            -- normaliza a texto, quita espacios y cambia coma por punto
            CASE
              WHEN PATINDEX('%[^0-9\.\-]%', REPLACE(REPLACE(LTRIM(RTRIM(CAST(Cantidad AS NVARCHAR(100)))), ' ', ''), ',', '.')) > 0
                   OR REPLACE(REPLACE(LTRIM(RTRIM(CAST(Cantidad AS NVARCHAR(100)))), ' ', ''), ',', '.') IN ('', '-', '.', '-.')
                THEN 0
              ELSE CONVERT(DECIMAL(38,6), REPLACE(REPLACE(LTRIM(RTRIM(CAST(Cantidad AS NVARCHAR(100)))), ' ', ''), ',', '.'))
            END
        END
      ) AS DECIMAL(38,6)) AS Cantidad,
      MIN(Registro)      AS RegistroPrimero,
      MAX(Registro)      AS RegistroUltimo,
      MAX(UsuarioID)     AS UsuarioID_Alguno
    FROM dbo.GPI_ConteoFisico
    WHERE ConteoID=@ConteoID
    GROUP BY UPPER(LTRIM(RTRIM(Item))), UPPER(LTRIM(RTRIM(Lote))),
             UPPER(LTRIM(RTRIM(Almacen))), UPPER(LTRIM(RTRIM(Localidad)))
  ),

  /* ===== AE AGRUPADO (As-Of) — sin TRY_CONVERT ===== */
  AE AS
  (
    SELECT
      UPPER(LTRIM(RTRIM([ID Item])))   AS Item,
      UPPER(LTRIM(RTRIM([Lote])))      AS Lote,
      UPPER(LTRIM(RTRIM([Almacén])))   AS Almacen,
      UPPER(LTRIM(RTRIM([Localidad]))) AS Localidad,
      CAST(SUM(
        CASE
          WHEN [Cantidad] IS NULL THEN 0
          ELSE
            CASE
              WHEN PATINDEX('%[^0-9\.\-]%', REPLACE(REPLACE(LTRIM(RTRIM(CAST([Cantidad] AS NVARCHAR(100)))), ' ', ''), ',', '.')) > 0
                   OR REPLACE(REPLACE(LTRIM(RTRIM(CAST([Cantidad] AS NVARCHAR(100)))), ' ', ''), ',', '.') IN ('', '-', '.', '-.')
                THEN 0
              ELSE CONVERT(DECIMAL(38,6), REPLACE(REPLACE(LTRIM(RTRIM(CAST([Cantidad] AS NVARCHAR(100)))), ' ', ''), ',', '.'))
            END
        END
      ) AS DECIMAL(38,6)) AS Cantidad,
      MAX([Nombre Artículo])    AS NombreArticulo,
      MAX([U.M.])               AS UM,
      MAX([IMA_ItemStatusCode]) AS IMA_ItemStatusCode
    FROM dbo.AE_ListarLotes
    WHERE
      (@Corte IS NULL)
      OR
      (
        [Fecha] IS NULL
        OR (ISDATE([Fecha]) = 1 AND CONVERT(DATETIME, [Fecha]) <= @Corte)
      )
    GROUP BY UPPER(LTRIM(RTRIM([ID Item]))),
             UPPER(LTRIM(RTRIM([Lote]))),
             UPPER(LTRIM(RTRIM([Almacén]))),
             UPPER(LTRIM(RTRIM([Localidad])))
  )

  SELECT
    /* AE block */
    A.Item           AS AE_IDItem,
    A.NombreArticulo AS AE_NombreArticulo,
    A.Almacen        AS AE_Almacen,
    A.Localidad      AS AE_Localidad,
    A.Lote           AS AE_Lote,
    ISNULL(A.Cantidad,0) AS AE_Cantidad,
    COALESCE(A.IMA_ItemStatusCode,'') AS AE_IMA_ItemStatusCode,

    /* Físico block */
    @ConteoID        AS Fis_ConteoID,
    F.Item           AS Fis_Item,
    F.Lote           AS Fis_Lote,
    ISNULL(F.Cantidad,0) AS Fis_Cantidad,
    F.Almacen        AS Fis_Almacen,
    F.Localidad      AS Fis_Localidad,
    F.RegistroPrimero AS Fis_Registro,
    F.UsuarioID_Alguno AS Fis_UsuarioID,

    /* Estado y diferencia */
    (ISNULL(F.Cantidad,0) - ISNULL(A.Cantidad,0)) AS Diferencia,
    CASE
      WHEN ISNULL(A.Cantidad,0)=0 AND ISNULL(F.Cantidad,0)>0 THEN 'HALLAZGO'
      WHEN ISNULL(A.Cantidad,0)>0 AND ISNULL(F.Cantidad,0)=0 THEN 'FALTANTE'
      WHEN ISNULL(A.Cantidad,0)=ISNULL(F.Cantidad,0)         THEN 'OK'
      WHEN ISNULL(F.Cantidad,0) > ISNULL(A.Cantidad,0)       THEN 'SOBRANTE'
      ELSE 'FALTANTE'
    END AS Estado
  FROM Fisico F
  FULL OUTER JOIN AE A
    ON F.Item=A.Item AND F.Lote=A.Lote
   AND F.Almacen=A.Almacen AND F.Localidad=A.Localidad
  ORDER BY COALESCE(A.Almacen,F.Almacen), COALESCE(A.Localidad,F.Localidad),
           COALESCE(A.Item,F.Item), COALESCE(A.Lote,F.Lote);
END
GO

----////////////////////////////////////////////---
CREATE OR ALTER PROCEDURE dbo.usp_Reporte_Consolidado_Basico
  @ConteoID INT
AS
BEGIN
  SET NOCOUNT ON;

  WITH Fisico AS (
    SELECT
      f.ConteoID,
      UPPER(LTRIM(RTRIM(f.Item)))      AS Item,
      UPPER(LTRIM(RTRIM(f.Lote)))      AS Lote,
      UPPER(LTRIM(RTRIM(f.Almacen)))   AS Almacen,
      UPPER(LTRIM(RTRIM(f.Localidad))) AS Localidad,
      SUM(
        CASE
          WHEN NULLIF(LTRIM(RTRIM(f.Cantidad)),'') IS NULL THEN 0
          WHEN PATINDEX('%[^0-9\.,-]%', LTRIM(RTRIM(f.Cantidad))) > 0 THEN 0
          ELSE CAST(REPLACE(REPLACE(LTRIM(RTRIM(f.Cantidad)),'.',''),',','.') AS DECIMAL(38,6))
        END
      ) AS Cantidad,
      MIN(f.Registro)  AS Registro,
      MAX(f.UsuarioID) AS UsuarioID
    FROM dbo.GPI_ConteoFisico f
    WHERE f.ConteoID=@ConteoID
    GROUP BY f.ConteoID, f.Item, f.Lote, f.Almacen, f.Localidad
  ),
  AE AS (
    SELECT
      UPPER(LTRIM(RTRIM([ID Item])))   AS Item,
      UPPER(LTRIM(RTRIM([Lote])))      AS Lote,
      UPPER(LTRIM(RTRIM([Almacén])))   AS Almacen,
      UPPER(LTRIM(RTRIM([Localidad]))) AS Localidad
    FROM dbo.AE_ListarLotes
    GROUP BY [ID Item],[Lote],[Almacén],[Localidad]
  )
  SELECT
    COALESCE(F.ConteoID, 0)   AS ConteoID,
    COALESCE(F.Item, A.Item)  AS Item,
    COALESCE(F.Lote, A.Lote)  AS Lote,
    COALESCE(F.Almacen, A.Almacen)     AS Almacen,
    COALESCE(F.Localidad, A.Localidad) AS Localidad,
    F.Cantidad,
    F.Registro,
    F.UsuarioID,
    CASE
      WHEN F.Item IS NOT NULL AND A.Item IS NOT NULL THEN 'OK'
      WHEN F.Item IS NOT NULL AND A.Item IS NULL THEN 'SOBRANTE'
      WHEN F.Item IS NULL AND A.Item IS NOT NULL THEN 'FALTANTE'
      ELSE 'HALLAZGO'
    END AS Estado
  FROM Fisico F
  FULL OUTER JOIN AE A
    ON F.Item=A.Item AND F.Lote=A.Lote
   AND F.Almacen=A.Almacen AND F.Localidad=A.Localidad
  ORDER BY Estado, Item, Lote, Almacen, Localidad;
END
GO

--------------s---//////////////////////////////////////////////////////////////----

CREATE OR ALTER PROCEDURE dbo.usp_Reporte_C_Confirmacion
  @ConteoID INT
AS
BEGIN
  SET NOCOUNT ON;

  /* ===== FÍSICO (Conteo) ===== */
  WITH Fisico AS (
    SELECT
      @ConteoID AS ConteoID,
      UPPER(LTRIM(RTRIM(f.Item)))      COLLATE DATABASE_DEFAULT AS Item,
      UPPER(LTRIM(RTRIM(f.Lote)))      COLLATE DATABASE_DEFAULT AS Lote,
      UPPER(LTRIM(RTRIM(f.Almacen)))   COLLATE DATABASE_DEFAULT AS Almacen,
      UPPER(LTRIM(RTRIM(f.Localidad))) COLLATE DATABASE_DEFAULT AS Localidad,
      SUM(
        CASE
          WHEN NULLIF(LTRIM(RTRIM(f.Cantidad)),'') IS NULL THEN 0
          WHEN PATINDEX('%[^0-9\.,-]%', LTRIM(RTRIM(f.Cantidad))) > 0 THEN 0
          ELSE CAST(REPLACE(REPLACE(LTRIM(RTRIM(f.Cantidad)), '.', ''), ',', '.') AS DECIMAL(38,6))
        END
      ) AS CantidadFisica,
      MIN(f.Registro)  AS Registro,
      MAX(f.UsuarioID) AS UsuarioID
    FROM dbo.GPI_ConteoFisico f
    WHERE f.ConteoID = @ConteoID
    GROUP BY f.Item, f.Lote, f.Almacen, f.Localidad
  ),
  /* ===== AE (Maestro) ===== */
  AE AS (
    SELECT
      UPPER(LTRIM(RTRIM([ID Item])))   COLLATE DATABASE_DEFAULT AS Item,
      UPPER(LTRIM(RTRIM([Lote])))      COLLATE DATABASE_DEFAULT AS Lote,
      UPPER(LTRIM(RTRIM([Almacén])))   COLLATE DATABASE_DEFAULT AS Almacen,
      UPPER(LTRIM(RTRIM([Localidad]))) COLLATE DATABASE_DEFAULT AS Localidad,
      SUM(
        CASE
          WHEN NULLIF(LTRIM(RTRIM([Cantidad])),'') IS NULL THEN 0
          WHEN PATINDEX('%[^0-9\.,-]%', LTRIM(RTRIM([Cantidad]))) > 0 THEN 0
          ELSE CAST(REPLACE(REPLACE(LTRIM(RTRIM([Cantidad])), '.', ''), ',', '.') AS DECIMAL(38,6))
        END
      ) AS CantidadAE
    FROM dbo.AE_ListarLotes
    GROUP BY [ID Item], [Lote], [Almacén], [Localidad]
  )
  /* ===== Envolver el UNION ALL y ordenar afuera ===== */
  SELECT *
  FROM (
    /* OK / FALTANTE / SOBRANTE */
    SELECT
      COALESCE(F.ConteoID, 0)            AS ConteoID,
      COALESCE(F.Item, A.Item)           AS Item,
      COALESCE(F.Lote, A.Lote)           AS Lote,
      COALESCE(F.Almacen, A.Almacen)     AS Almacen,
      COALESCE(F.Localidad, A.Localidad) AS Localidad,
      ISNULL(F.CantidadFisica, 0)        AS CantidadFisica,
      ISNULL(A.CantidadAE, 0)            AS CantidadAE,
      F.Registro,
      F.UsuarioID,
      CAST(NULL AS NVARCHAR(200))        AS Detalle,
      CASE
        WHEN ISNULL(F.CantidadFisica,0) = ISNULL(A.CantidadAE,0)
             AND F.Item IS NOT NULL AND A.Item IS NOT NULL THEN 'OK'
        WHEN ISNULL(F.CantidadFisica,0) < ISNULL(A.CantidadAE,0) THEN 'FALTANTE'
        WHEN ISNULL(F.CantidadFisica,0) > ISNULL(A.CantidadAE,0) THEN 'SOBRANTE'
        ELSE 'OK'
      END AS Estado
    FROM Fisico F
    FULL OUTER JOIN AE A
      ON F.Item=A.Item AND F.Lote=A.Lote
     AND F.Almacen=A.Almacen AND F.Localidad=A.Localidad

    UNION ALL

    /* HALLAZGOS */
    SELECT
      @ConteoID                            AS ConteoID,
      UPPER(LTRIM(RTRIM(h.Item)))          AS Item,
      UPPER(LTRIM(RTRIM(h.Lote)))          AS Lote,
      UPPER(LTRIM(RTRIM(h.Almacen)))       AS Almacen,
      UPPER(LTRIM(RTRIM(h.Localidad)))     AS Localidad,
      CASE 
        WHEN NULLIF(LTRIM(RTRIM(h.Cantidad)),'') IS NULL THEN 0
        WHEN PATINDEX('%[^0-9\.,-]%', LTRIM(RTRIM(h.Cantidad))) > 0 THEN 0
        ELSE CAST(REPLACE(REPLACE(LTRIM(RTRIM(h.Cantidad)), '.', ''), ',', '.') AS DECIMAL(38,6))
      END                                   AS CantidadFisica,
      CAST(NULL AS DECIMAL(38,6))           AS CantidadAE,
      h.Registro,
      h.UsuarioID,
      ISNULL(NULLIF(LTRIM(RTRIM(h.Detalle)),''),'HALLAZGO MANUAL') AS Detalle,
      'HALLAZGO'                            AS Estado
    FROM dbo.GPI_ConteoFisHallazgo h
    WHERE h.ConteoID = @ConteoID
  ) R
  ORDER BY
    CASE R.Estado 
      WHEN 'OK' THEN 1
      WHEN 'HALLAZGO' THEN 2
      WHEN 'FALTANTE' THEN 3
      ELSE 4 -- SOBRANTE
    END,
    R.Item, R.Lote, R.Almacen, R.Localidad;
END
GO
