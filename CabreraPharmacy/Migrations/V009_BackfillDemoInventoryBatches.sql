-- Restore the existing positive product quantities in batch-based inventory views.
-- Each product receives a batch only when it has stock but no inventory batches.
-- Reruns are safe because batch numbers are deterministic per product.

INSERT INTO inventory_batch (
    product_ID, batch_no, expiry_date, quantity_received, quantity_remaining,
    date_received, supplier_ID
)
SELECT p.product_ID, CONCAT('LEGACY-DEMO-', p.product_ID),
       DATE_ADD(CURDATE(), INTERVAL 4 YEAR), p.stock_quantity, p.stock_quantity,
       CURDATE(), p.supplier_ID
FROM product p
WHERE p.stock_quantity > 0
  AND NOT EXISTS (
      SELECT 1 FROM inventory_batch b WHERE b.product_ID = p.product_ID
  );

-- An explicit expired demo batch for testing expiry status. The product retains
-- the regular stocked batch, so this adds an expired example without zeroing it.
INSERT INTO inventory_batch (
    product_ID, batch_no, expiry_date, quantity_received, quantity_remaining,
    date_received, supplier_ID
)
SELECT p.product_ID, 'DEMO-SUP-EXPIRED-003',
       DATE_SUB(CURDATE(), INTERVAL 30 DAY), 10, 10,
       DATE_SUB(CURDATE(), INTERVAL 180 DAY), p.supplier_ID
FROM product p
WHERE p.CPR_number = 'DEMO-MED-SUP-003'
  AND NOT EXISTS (
      SELECT 1 FROM inventory_batch b
      WHERE b.product_ID = p.product_ID
        AND b.batch_no = 'DEMO-SUP-EXPIRED-003'
  );

UPDATE product p
SET p.stock_quantity = (
    SELECT COALESCE(SUM(b.quantity_remaining), 0)
    FROM inventory_batch b
    WHERE b.product_ID = p.product_ID
)
WHERE p.CPR_number = 'DEMO-MED-SUP-003';
