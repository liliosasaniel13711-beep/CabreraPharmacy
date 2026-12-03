-- Add relevant subcategories below Medical Supply and classify the demo supplies.
-- Safe to rerun: category codes are stable and product assignments are repeatable.

SET @medical_supply_parent_id = (
    SELECT category_ID FROM product_category
    WHERE category_name = 'Medical Supply' AND parent_category_id IS NULL
    ORDER BY category_ID LIMIT 1
);

SET @medical_supply_created_by = (
    SELECT created_by FROM product_category
    WHERE category_ID = @medical_supply_parent_id
);

INSERT INTO product_category (created_by, category_name, prescription_required, category_desc, category_code, is_active, parent_category_id)
SELECT @medical_supply_created_by, 'Personal Protective Equipment', 0, 'Masks, gloves, and protective wear', 'MEDSUP-PPE', 1, @medical_supply_parent_id
WHERE @medical_supply_parent_id IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM product_category WHERE category_code = 'MEDSUP-PPE');

INSERT INTO product_category (created_by, category_name, prescription_required, category_desc, category_code, is_active, parent_category_id)
SELECT @medical_supply_created_by, 'Wound Care and Dressings', 0, 'Gauze, cotton, tape, and bandages', 'MEDSUP-WOUND', 1, @medical_supply_parent_id
WHERE @medical_supply_parent_id IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM product_category WHERE category_code = 'MEDSUP-WOUND');

INSERT INTO product_category (created_by, category_name, prescription_required, category_desc, category_code, is_active, parent_category_id)
SELECT @medical_supply_created_by, 'Injection Supplies', 0, 'Syringes and injection accessories', 'MEDSUP-INJECTION', 1, @medical_supply_parent_id
WHERE @medical_supply_parent_id IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM product_category WHERE category_code = 'MEDSUP-INJECTION');

INSERT INTO product_category (created_by, category_name, prescription_required, category_desc, category_code, is_active, parent_category_id)
SELECT @medical_supply_created_by, 'Diagnostic Equipment', 0, 'Basic diagnostic devices', 'MEDSUP-DIAGNOSTIC', 1, @medical_supply_parent_id
WHERE @medical_supply_parent_id IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM product_category WHERE category_code = 'MEDSUP-DIAGNOSTIC');

INSERT INTO product_category (created_by, category_name, prescription_required, category_desc, category_code, is_active, parent_category_id)
SELECT @medical_supply_created_by, 'Examination Supplies', 0, 'Tongue depressors and examination consumables', 'MEDSUP-EXAM', 1, @medical_supply_parent_id
WHERE @medical_supply_parent_id IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM product_category WHERE category_code = 'MEDSUP-EXAM');

UPDATE product p
INNER JOIN product_category c ON c.category_code = 'MEDSUP-PPE'
SET p.category_ID = c.category_ID
WHERE p.CPR_number IN ('DEMO-MED-SUP-001', 'DEMO-MED-SUP-002', 'DEMO-MED-SUP-010');

UPDATE product p
INNER JOIN product_category c ON c.category_code = 'MEDSUP-WOUND'
SET p.category_ID = c.category_ID
WHERE p.CPR_number IN ('DEMO-MED-SUP-003', 'DEMO-MED-SUP-004', 'DEMO-MED-SUP-005', 'DEMO-MED-SUP-006');

UPDATE product p
INNER JOIN product_category c ON c.category_code = 'MEDSUP-INJECTION'
SET p.category_ID = c.category_ID
WHERE p.CPR_number = 'DEMO-MED-SUP-007';

UPDATE product p
INNER JOIN product_category c ON c.category_code = 'MEDSUP-DIAGNOSTIC'
SET p.category_ID = c.category_ID
WHERE p.CPR_number = 'DEMO-MED-SUP-009';

UPDATE product p
INNER JOIN product_category c ON c.category_code = 'MEDSUP-EXAM'
SET p.category_ID = c.category_ID
WHERE p.CPR_number = 'DEMO-MED-SUP-008';
