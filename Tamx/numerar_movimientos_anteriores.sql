-- Numera los traslados (TR) y bajas (BJ) hechos antes de que existiera el comprobante,
-- para que salga el boton de imprimir. Se corre una sola vez; si se repite no cambia nada.
SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRANSACTION;

-- Traslados: la salida y la entrada deben quedar con el mismo numero
;WITH Salidas AS
(
    SELECT InventoryMovementId, CorporationId, ProductId, ABS(Quantity) AS Cantidad,
           ROW_NUMBER() OVER (PARTITION BY CorporationId, ProductId, ABS(Quantity) ORDER BY DateCreated) AS Pareja,
           ROW_NUMBER() OVER (PARTITION BY CorporationId ORDER BY DateCreated) AS Orden
    FROM InventoryMovements
    WHERE MovementType = 5 AND DocumentNumber IS NULL
),
Entradas AS
(
    SELECT InventoryMovementId, CorporationId, ProductId, ABS(Quantity) AS Cantidad,
           ROW_NUMBER() OVER (PARTITION BY CorporationId, ProductId, ABS(Quantity) ORDER BY DateCreated) AS Pareja
    FROM InventoryMovements
    WHERE MovementType = 6 AND DocumentNumber IS NULL
)
SELECT s.InventoryMovementId AS SalidaId, e.InventoryMovementId AS EntradaId, s.CorporationId,
       r.Transfers + s.Orden AS Numero
INTO #Traslados
FROM Salidas s
JOIN Entradas e ON e.CorporationId = s.CorporationId AND e.ProductId = s.ProductId
               AND e.Cantidad = s.Cantidad AND e.Pareja = s.Pareja
JOIN Registers r ON r.CorporationId = s.CorporationId;

UPDATE m SET m.DocumentNumber = t.Numero
FROM InventoryMovements m
JOIN #Traslados t ON m.InventoryMovementId IN (t.SalidaId, t.EntradaId);

UPDATE r SET r.Transfers = t.Ultimo
FROM Registers r
JOIN (SELECT CorporationId, MAX(Numero) AS Ultimo FROM #Traslados GROUP BY CorporationId) t
  ON t.CorporationId = r.CorporationId;

-- Bajas
SELECT m.InventoryMovementId, m.CorporationId,
       r.StockRemovals + ROW_NUMBER() OVER (PARTITION BY m.CorporationId ORDER BY m.DateCreated) AS Numero
INTO #Bajas
FROM InventoryMovements m
JOIN Registers r ON r.CorporationId = m.CorporationId
WHERE m.MovementType = 3 AND m.DocumentNumber IS NULL;

UPDATE m SET m.DocumentNumber = b.Numero
FROM InventoryMovements m
JOIN #Bajas b ON b.InventoryMovementId = m.InventoryMovementId;

UPDATE r SET r.StockRemovals = b.Ultimo
FROM Registers r
JOIN (SELECT CorporationId, MAX(Numero) AS Ultimo FROM #Bajas GROUP BY CorporationId) b
  ON b.CorporationId = r.CorporationId;

SELECT (SELECT COUNT(*) FROM #Traslados) AS TrasladosNumerados,
       (SELECT COUNT(*) FROM #Bajas) AS BajasNumeradas;

DROP TABLE #Traslados;
DROP TABLE #Bajas;

COMMIT TRANSACTION;
