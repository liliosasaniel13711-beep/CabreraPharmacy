USE cabreradb;

-- The current schema has category_desc and date_created, but no last_updated.
-- Place the fields after existing columns and skip either one if already present.
SET @add_storage_condition = IF(
    (SELECT COUNT(*) FROM information_schema.columns
     WHERE table_schema = DATABASE()
       AND table_name = 'product_category'
       AND column_name = 'storage_condition') = 0,
    'ALTER TABLE product_category ADD COLUMN storage_condition VARCHAR(100) NOT NULL DEFAULT ''Room Temperature'' AFTER category_desc',
    'SELECT 1'
);
PREPARE add_storage_condition_stmt FROM @add_storage_condition;
EXECUTE add_storage_condition_stmt;
DEALLOCATE PREPARE add_storage_condition_stmt;

SET @add_discount_eligible = IF(
    (SELECT COUNT(*) FROM information_schema.columns
     WHERE table_schema = DATABASE()
       AND table_name = 'product_category'
       AND column_name = 'discount_eligible') = 0,
    'ALTER TABLE product_category ADD COLUMN discount_eligible TINYINT(1) NOT NULL DEFAULT 1 AFTER storage_condition',
    'SELECT 1'
);
PREPARE add_discount_eligible_stmt FROM @add_discount_eligible;
EXECUTE add_discount_eligible_stmt;
DEALLOCATE PREPARE add_discount_eligible_stmt;

UPDATE product_category
SET storage_condition = 'Cool & Dry Place (15-25°C)', discount_eligible = 1
WHERE category_ID IN (1, 2, 4, 5);

UPDATE product_category
SET storage_condition = 'Room Temperature (Below 30°C)', discount_eligible = 1
WHERE category_ID IN (3, 6);

UPDATE product_category
SET storage_condition = 'Dry & Clean Area', discount_eligible = 0
WHERE category_ID = 7 OR parent_category_id = 7;

SELECT COUNT(*) AS product_category_columns
FROM information_schema.columns
WHERE table_schema = DATABASE()
  AND table_name = 'product_category';

SHOW COLUMNS FROM product_category;
