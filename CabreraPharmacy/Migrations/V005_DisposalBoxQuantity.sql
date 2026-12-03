-- Apply once to a database that already has V004_ExpiredInventoryDisposal.sql installed.
SET @disposal_box_column_exists = (
    SELECT COUNT(*)
    FROM INFORMATION_SCHEMA.COLUMNS
    WHERE TABLE_SCHEMA = DATABASE()
      AND TABLE_NAME = 'inventory_disposals'
      AND COLUMN_NAME = 'quantity_per_box_snapshot'
);
SET @disposal_box_ddl = IF(
    @disposal_box_column_exists = 0,
    'ALTER TABLE inventory_disposals ADD COLUMN quantity_per_box_snapshot INT NOT NULL DEFAULT 1 AFTER quantity_disposed',
    'SELECT 1'
);
PREPARE disposal_box_stmt FROM @disposal_box_ddl;
EXECUTE disposal_box_stmt;
DEALLOCATE PREPARE disposal_box_stmt;

-- Backfill existing disposal records with the product's current configured box size.
UPDATE inventory_disposals d
INNER JOIN product p ON p.product_ID = d.product_id
SET d.quantity_per_box_snapshot = GREATEST(COALESCE(p.quantity_per_box, 1), 1);
