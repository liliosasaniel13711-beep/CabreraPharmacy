-- Apply once on the host database as a MySQL administrator.
-- The original inventory batch row is retained for sales/quarantine history;
-- disposal sets its remaining quantity to zero and writes this immutable snapshot.
CREATE TABLE IF NOT EXISTS inventory_disposals (
    disposal_id BIGINT NOT NULL AUTO_INCREMENT PRIMARY KEY,
    batch_id BIGINT NOT NULL,
    product_id INT NOT NULL,
    brand_name VARCHAR(150) NOT NULL,
    generic_name VARCHAR(150) NOT NULL,
    batch_no VARCHAR(80) NOT NULL,
    quantity_disposed INT NOT NULL,
    quantity_per_box_snapshot INT NOT NULL DEFAULT 1,
    unit VARCHAR(50) NOT NULL,
    expiry_date DATE NOT NULL,
    disposed_by_user_id INT NOT NULL,
    disposed_by_name VARCHAR(100) NOT NULL,
    disposed_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    INDEX idx_inventory_disposals_date (disposed_at),
    INDEX idx_inventory_disposals_product (product_id),
    UNIQUE KEY uq_inventory_disposals_batch (batch_id)
) ENGINE=InnoDB;

-- For a least-privilege LAN account, include table DML privileges for the new table.
GRANT SELECT, INSERT, UPDATE, DELETE ON cabreradb.inventory_disposals TO 'cabrera_pos'@'%';
FLUSH PRIVILEGES;
