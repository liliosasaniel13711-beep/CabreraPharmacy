-- Add 10 clearly labeled demo medical supplies and stocked batches.
-- Safe to re-run: supplier, product CPR numbers, and product/batch pairs are stable.

SET @demo_supply_category_id = (
    SELECT category_ID FROM product_category
    WHERE category_name = 'Medical Supply' AND parent_category_id IS NULL
    ORDER BY category_ID LIMIT 1
);

INSERT INTO supplier (
    company_name, contact_person, contact_number, complete_address, LTO_number,
    TIN_number, email_address, business_permit_no, payment_terms, lead_time_days,
    is_active, internal_notes
)
SELECT 'Demo Medical Supplies Supplier', 'Demo Contact', 'N/A', 'Demo record only',
       'DEMO-LTO-MED-SUP-001', 'DEMO-TIN-MED-SUP-001', NULL,
       'DEMO-PERMIT-MED-SUP-001', 'N/A', 0, 1, 'Seeded for demonstration and testing only.'
WHERE NOT EXISTS (
    SELECT 1 FROM supplier WHERE company_name = 'Demo Medical Supplies Supplier'
);

SET @demo_supply_supplier_id = (
    SELECT supplier_ID FROM supplier
    WHERE company_name = 'Demo Medical Supplies Supplier'
    ORDER BY supplier_ID LIMIT 1
);

INSERT INTO product (
    category_ID, supplier_ID, brand_name, generic_name, CPR_number, item_placement,
    quantity_per_box, units_per_blister, reorder_point, retail_price,
    wholesale_price_per_box, dosage_strength, unit_of_measure, manufacturer_name
)
SELECT @demo_supply_category_id, @demo_supply_supplier_id, demo.brand_name, demo.generic_name,
       demo.cpr_number, demo.item_placement, demo.quantity_per_box, 0, demo.reorder_point,
       demo.retail_price, demo.wholesale_price_per_box, 'N/A', demo.unit_of_measure, 'DemoCare Supplies'
FROM (
    SELECT 'DemoCare 3-Ply Surgical Mask' AS brand_name, 'Disposable Surgical Face Mask, 3-Ply' AS generic_name, 'DEMO-MED-SUP-001' AS cpr_number, 'Medical Cabinet A - Bin 1' AS item_placement, 50 AS quantity_per_box, 100 AS reorder_point, 2.00 AS retail_price, 75.00 AS wholesale_price_per_box, 'Piece' AS unit_of_measure
    UNION ALL SELECT 'DemoCare Nitrile Gloves Medium', 'Nitrile Examination Gloves, Medium', 'DEMO-MED-SUP-002', 'Medical Cabinet A - Bin 2', 50, 50, 4.50, 200.00, 'Pair'
    UNION ALL SELECT 'DemoCare Sterile Gauze 4x4', 'Sterile Gauze Pads, 4 x 4 Inch', 'DEMO-MED-SUP-003', 'Medical Cabinet A - Bin 3', 10, 20, 15.00, 120.00, 'Pack'
    UNION ALL SELECT 'DemoCare Cotton Balls 100g', 'Absorbent Cotton Balls, 100 g', 'DEMO-MED-SUP-004', 'Medical Cabinet A - Bin 4', 24, 24, 45.00, 900.00, 'Pack'
    UNION ALL SELECT 'DemoCare Medical Tape 1in', 'Medical Adhesive Tape, 1 Inch', 'DEMO-MED-SUP-005', 'Medical Cabinet A - Bin 5', 12, 12, 25.00, 240.00, 'Roll'
    UNION ALL SELECT 'DemoCare Elastic Bandage 3in', 'Elastic Bandage, 3 Inch', 'DEMO-MED-SUP-006', 'Medical Cabinet A - Bin 6', 10, 10, 65.00, 600.00, 'Roll'
    UNION ALL SELECT 'DemoCare Syringe 5mL', 'Disposable Syringe with Needle, 5 mL', 'DEMO-MED-SUP-007', 'Medical Cabinet B - Bin 1', 100, 100, 5.00, 450.00, 'Piece'
    UNION ALL SELECT 'DemoCare Wooden Tongue Depressor', 'Wooden Tongue Depressor', 'DEMO-MED-SUP-008', 'Medical Cabinet B - Bin 2', 100, 100, 1.00, 75.00, 'Piece'
    UNION ALL SELECT 'DemoCare Digital Thermometer', 'Digital Clinical Thermometer', 'DEMO-MED-SUP-009', 'Medical Cabinet B - Bin 3', 20, 10, 120.00, 2100.00, 'Piece'
    UNION ALL SELECT 'DemoCare Surgical Cap', 'Disposable Surgical Cap', 'DEMO-MED-SUP-010', 'Medical Cabinet B - Bin 4', 100, 100, 3.00, 250.00, 'Piece'
) AS demo
WHERE @demo_supply_category_id IS NOT NULL
  AND @demo_supply_supplier_id IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM product p WHERE p.CPR_number = demo.cpr_number);

INSERT INTO inventory_batch (
    product_ID, batch_no, expiry_date, quantity_received, quantity_remaining,
    date_received, supplier_ID
)
SELECT p.product_ID, demo.batch_no, '2030-12-31', demo.stock_quantity,
       demo.stock_quantity, CURDATE(), @demo_supply_supplier_id
FROM (
    SELECT 'DEMO-MED-SUP-001' AS cpr_number, 'DEMO-SUP-BATCH-001' AS batch_no, 500 AS stock_quantity
    UNION ALL SELECT 'DEMO-MED-SUP-002', 'DEMO-SUP-BATCH-002', 250
    UNION ALL SELECT 'DEMO-MED-SUP-003', 'DEMO-SUP-BATCH-003', 100
    UNION ALL SELECT 'DEMO-MED-SUP-004', 'DEMO-SUP-BATCH-004', 120
    UNION ALL SELECT 'DEMO-MED-SUP-005', 'DEMO-SUP-BATCH-005', 120
    UNION ALL SELECT 'DEMO-MED-SUP-006', 'DEMO-SUP-BATCH-006', 60
    UNION ALL SELECT 'DEMO-MED-SUP-007', 'DEMO-SUP-BATCH-007', 500
    UNION ALL SELECT 'DEMO-MED-SUP-008', 'DEMO-SUP-BATCH-008', 300
    UNION ALL SELECT 'DEMO-MED-SUP-009', 'DEMO-SUP-BATCH-009', 40
    UNION ALL SELECT 'DEMO-MED-SUP-010', 'DEMO-SUP-BATCH-010', 400
) AS demo
INNER JOIN product p ON p.CPR_number = demo.cpr_number
LEFT JOIN inventory_batch b ON b.product_ID = p.product_ID AND b.batch_no = demo.batch_no
WHERE b.batch_id IS NULL;

UPDATE product p
INNER JOIN (
    SELECT 'DEMO-MED-SUP-001' AS cpr_number UNION ALL SELECT 'DEMO-MED-SUP-002'
    UNION ALL SELECT 'DEMO-MED-SUP-003' UNION ALL SELECT 'DEMO-MED-SUP-004'
    UNION ALL SELECT 'DEMO-MED-SUP-005' UNION ALL SELECT 'DEMO-MED-SUP-006'
    UNION ALL SELECT 'DEMO-MED-SUP-007' UNION ALL SELECT 'DEMO-MED-SUP-008'
    UNION ALL SELECT 'DEMO-MED-SUP-009' UNION ALL SELECT 'DEMO-MED-SUP-010'
) AS demo ON demo.cpr_number = p.CPR_number
SET p.stock_quantity = (
    SELECT COALESCE(SUM(b.quantity_remaining), 0)
    FROM inventory_batch b WHERE b.product_ID = p.product_ID
);

SELECT COUNT(*) AS seeded_medical_supply_products
FROM product WHERE CPR_number LIKE 'DEMO-MED-SUP-%';
