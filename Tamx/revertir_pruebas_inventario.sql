-- Borra los traslados y bajas de PRUEBA hechos antes del comprobante y devuelve las existencias.
-- El borrado es definitivo. No toca compras ni movimientos hechos despues del 26/12/2026 12:55 (hora local).
SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRANSACTION;

-- 3 = baja, 5 = traslado salida, 6 = traslado entrada. La fecha limite esta en UTC
SELECT InventoryMovementId, CorporationId, ProductId, ProductStorageId, Quantity
INTO #Pruebas
FROM InventoryMovements
WHERE MovementType IN (3, 5, 6) AND DateCreated < '2026-12-26T17:55:00';

-- Quantity tiene signo: restarla deshace el movimiento
UPDATE s SET s.Stock = s.Stock - p.Cambio
FROM ProductStocks s
JOIN (SELECT CorporationId, ProductId, ProductStorageId, SUM(Quantity) AS Cambio
      FROM #Pruebas
      GROUP BY CorporationId, ProductId, ProductStorageId) p
  ON p.CorporationId = s.CorporationId AND p.ProductId = s.ProductId AND p.ProductStorageId = s.ProductStorageId;

DELETE m
FROM InventoryMovements m
JOIN #Pruebas p ON p.InventoryMovementId = m.InventoryMovementId;

-- Los consecutivos quedan en el ultimo numero que siga existiendo (0 si no hay ninguno)
UPDATE r SET
    r.Transfers = ISNULL((SELECT MAX(DocumentNumber) FROM InventoryMovements m
                          WHERE m.CorporationId = r.CorporationId AND m.MovementType IN (5, 6)), 0),
    r.StockRemovals = ISNULL((SELECT MAX(DocumentNumber) FROM InventoryMovements m
                              WHERE m.CorporationId = r.CorporationId AND m.MovementType = 3), 0)
FROM Registers r;

SELECT COUNT(*) AS MovimientosBorrados FROM #Pruebas;

DROP TABLE #Pruebas;

COMMIT TRANSACTION;
