Imports MySql.Data.MySqlClient
Imports System.Data

Public Class ProductManager

    Private Shared itemPlacementColumnEnsured As Boolean = False
    Private Shared blisterPackColumnEnsured As Boolean = False
    Private Shared demoMedicalSuppliesSeeded As Boolean = False
    Private Shared demoMedicalSupplyCategoriesSeeded As Boolean = False
    Private Shared legacyStockBatchesSeeded As Boolean = False

    Public Shared Sub ResetSchemaCache()
        itemPlacementColumnEnsured = False
        blisterPackColumnEnsured = False
        demoMedicalSuppliesSeeded = False
        demoMedicalSupplyCategoriesSeeded = False
        legacyStockBatchesSeeded = False
    End Sub

    Private Shared Sub EnsureItemPlacementColumn(conn As MySqlConnection)
        If itemPlacementColumnEnsured Then Return
        Try
            If ColumnExists(conn, "product", "item_placement") Then
                itemPlacementColumnEnsured = True
                Return
            End If
            Using cmd As New MySqlCommand("ALTER TABLE product ADD COLUMN item_placement VARCHAR(100) DEFAULT 'Unassigned' AFTER CPR_number;", conn)
                cmd.ExecuteNonQuery()
            End Using
            itemPlacementColumnEnsured = True
        Catch
            itemPlacementColumnEnsured = True
        End Try
    End Sub

    Private Shared Sub EnsureBlisterPackColumn(conn As MySqlConnection)
        If blisterPackColumnEnsured Then Return
        If Not ColumnExists(conn, "product", "units_per_blister") Then
            Try
                Using cmd As New MySqlCommand("ALTER TABLE product ADD COLUMN units_per_blister INT NOT NULL DEFAULT 0 AFTER quantity_per_box;", conn)
                    cmd.ExecuteNonQuery()
                End Using
            Catch ex As MySqlException When ex.Number = 1060
                ' Column already added by another LAN client.
            End Try
        End If
        SeedBlisterPackDemoData(conn)
        NormalizeBlisterPackEligibility(conn)
        blisterPackColumnEnsured = True
    End Sub

    Public Shared Function IsBlisterEligibleUnit(unitOfMeasure As String) As Boolean
        Dim normalized = If(unitOfMeasure, String.Empty).Trim().ToLowerInvariant()
        Return normalized.Contains("tablet") OrElse
               normalized.Contains("capsule") OrElse
               normalized.Contains("caplet") OrElse
               normalized.Contains("lozenge") OrElse
               normalized.Contains("effervescent tab")
    End Function

    Private Shared Sub SeedBlisterPackDemoData(conn As MySqlConnection)
        If Not TableExists(conn, "pharmacy_feature_migrations") Then Return

        Const migrationKey = "V002"
        Using checkCommand As New MySqlCommand("SELECT COUNT(*) FROM pharmacy_feature_migrations WHERE migration_version = @migrationVersion", conn)
            checkCommand.Parameters.AddWithValue("@migrationVersion", migrationKey)
            If Convert.ToInt32(checkCommand.ExecuteScalar()) > 0 Then Return
        End Using

        Const eligibleUnits = "(LOWER(COALESCE(unit_of_measure, '')) LIKE '%tablet%' OR " &
                              "LOWER(COALESCE(unit_of_measure, '')) LIKE '%capsule%' OR " &
                              "LOWER(COALESCE(unit_of_measure, '')) LIKE '%caplet%' OR " &
                              "LOWER(COALESCE(unit_of_measure, '')) LIKE '%lozenge%' OR " &
                              "LOWER(COALESCE(unit_of_measure, '')) LIKE '%effervescent tab%')"
        Using seedCommand As New MySqlCommand("UPDATE product SET units_per_blister = 10 WHERE units_per_blister = 0 AND " & eligibleUnits, conn)
            seedCommand.ExecuteNonQuery()
        End Using

        If ColumnExists(conn, "pharmacy_feature_migrations", "migration_name") Then
            Using recordCommand As New MySqlCommand("INSERT IGNORE INTO pharmacy_feature_migrations (migration_version, migration_name) VALUES (@version, @name)", conn)
                recordCommand.Parameters.AddWithValue("@version", migrationKey)
                recordCommand.Parameters.AddWithValue("@name", "Retail blister pack demo values")
                recordCommand.ExecuteNonQuery()
            End Using
        Else
            Using recordCommand As New MySqlCommand("INSERT IGNORE INTO pharmacy_feature_migrations (migration_version) VALUES (@version)", conn)
                recordCommand.Parameters.AddWithValue("@version", migrationKey)
                recordCommand.ExecuteNonQuery()
            End Using
        End If
    End Sub

    Private Shared Sub NormalizeBlisterPackEligibility(conn As MySqlConnection)
        If Not TableExists(conn, "pharmacy_feature_migrations") Then Return

        Const migrationVersion = "V006"
        Using checkCommand As New MySqlCommand("SELECT COUNT(*) FROM pharmacy_feature_migrations WHERE migration_version = @version", conn)
            checkCommand.Parameters.AddWithValue("@version", migrationVersion)
            If Convert.ToInt32(checkCommand.ExecuteScalar()) > 0 Then Return
        End Using

        Const eligibleUnits = "(LOWER(COALESCE(unit_of_measure, '')) LIKE '%tablet%' OR " &
                              "LOWER(COALESCE(unit_of_measure, '')) LIKE '%capsule%' OR " &
                              "LOWER(COALESCE(unit_of_measure, '')) LIKE '%caplet%' OR " &
                              "LOWER(COALESCE(unit_of_measure, '')) LIKE '%lozenge%' OR " &
                              "LOWER(COALESCE(unit_of_measure, '')) LIKE '%effervescent tab%')"
        Using normalizeCommand As New MySqlCommand("UPDATE product SET units_per_blister = 0 WHERE NOT " & eligibleUnits, conn)
            normalizeCommand.ExecuteNonQuery()
        End Using

        If ColumnExists(conn, "pharmacy_feature_migrations", "migration_name") Then
            Using recordCommand As New MySqlCommand("INSERT IGNORE INTO pharmacy_feature_migrations (migration_version, migration_name) VALUES (@version, @name)", conn)
                recordCommand.Parameters.AddWithValue("@version", migrationVersion)
                recordCommand.Parameters.AddWithValue("@name", "Restrict blister packs to solid oral dosage forms")
                recordCommand.ExecuteNonQuery()
            End Using
        Else
            Using recordCommand As New MySqlCommand("INSERT IGNORE INTO pharmacy_feature_migrations (migration_version) VALUES (@version)", conn)
                recordCommand.Parameters.AddWithValue("@version", migrationVersion)
                recordCommand.ExecuteNonQuery()
            End Using
        End If
    End Sub
    Private Shared Sub SeedItemPlacementDemoData(conn As MySqlConnection)
        If Not TableExists(conn, "pharmacy_feature_migrations") Then Return

        Const migrationVersion = "V003"
        Using checkCommand As New MySqlCommand("SELECT COUNT(*) FROM pharmacy_feature_migrations WHERE migration_version = @version", conn)
            checkCommand.Parameters.AddWithValue("@version", migrationVersion)
            If Convert.ToInt32(checkCommand.ExecuteScalar()) > 0 Then Return
        End Using

        Const seedQuery = "UPDATE product SET item_placement = CONCAT('Shelf ', CHAR(65 + MOD(product_ID - 1, 6)), ' - Row ', FLOOR((product_ID - 1) / 6) + 1) " &
                          "WHERE item_placement IS NULL OR TRIM(item_placement) = '' OR LOWER(TRIM(item_placement)) = 'unassigned'"
        Using seedCommand As New MySqlCommand(seedQuery, conn)
            seedCommand.ExecuteNonQuery()
        End Using

        If ColumnExists(conn, "pharmacy_feature_migrations", "migration_name") Then
            Using recordCommand As New MySqlCommand("INSERT IGNORE INTO pharmacy_feature_migrations (migration_version, migration_name) VALUES (@version, @name)", conn)
                recordCommand.Parameters.AddWithValue("@version", migrationVersion)
                recordCommand.Parameters.AddWithValue("@name", "Dummy product shelf placements")
                recordCommand.ExecuteNonQuery()
            End Using
        Else
            Using recordCommand As New MySqlCommand("INSERT IGNORE INTO pharmacy_feature_migrations (migration_version) VALUES (@version)", conn)
                recordCommand.Parameters.AddWithValue("@version", migrationVersion)
                recordCommand.ExecuteNonQuery()
            End Using
        End If
    End Sub

    Private Shared Sub SeedDemoMedicalSupplies(conn As MySqlConnection)
        If demoMedicalSuppliesSeeded Then Return

        Const categoryQuery = "SELECT category_ID FROM product_category WHERE category_name = 'Medical Supply' AND parent_category_id IS NULL ORDER BY category_ID LIMIT 1"
        Dim categoryId As Integer
        Using command As New MySqlCommand(categoryQuery, conn)
            Dim result = command.ExecuteScalar()
            If result Is Nothing OrElse Convert.IsDBNull(result) Then Return
            categoryId = Convert.ToInt32(result)
        End Using

        Const supplierInsert = "INSERT INTO supplier (company_name, contact_person, contact_number, complete_address, LTO_number, TIN_number, email_address, business_permit_no, payment_terms, lead_time_days, is_active, internal_notes) " &
                               "SELECT 'Demo Medical Supplies Supplier', 'Demo Contact', 'N/A', 'Demo record only', 'DEMO-LTO-MED-SUP-001', 'DEMO-TIN-MED-SUP-001', NULL, 'DEMO-PERMIT-MED-SUP-001', 'N/A', 0, 1, 'Seeded for demonstration and testing only.' " &
                               "WHERE NOT EXISTS (SELECT 1 FROM supplier WHERE company_name = 'Demo Medical Supplies Supplier')"
        Using command As New MySqlCommand(supplierInsert, conn)
            command.ExecuteNonQuery()
        End Using

        Dim supplierId As Integer
        Using command As New MySqlCommand("SELECT supplier_ID FROM supplier WHERE company_name = 'Demo Medical Supplies Supplier' ORDER BY supplier_ID LIMIT 1", conn)
            supplierId = Convert.ToInt32(command.ExecuteScalar())
        End Using

        Dim demoItems As New List(Of DemoMedicalSupplySeed) From {
            New DemoMedicalSupplySeed("DemoCare 3-Ply Surgical Mask", "Disposable Surgical Face Mask, 3-Ply", "DEMO-MED-SUP-001", "Medical Cabinet A - Bin 1", 50, 100, 2D, 75D, "Piece", 500, "DEMO-SUP-BATCH-001"),
            New DemoMedicalSupplySeed("DemoCare Nitrile Gloves Medium", "Nitrile Examination Gloves, Medium", "DEMO-MED-SUP-002", "Medical Cabinet A - Bin 2", 50, 50, 4.5D, 200D, "Pair", 250, "DEMO-SUP-BATCH-002"),
            New DemoMedicalSupplySeed("DemoCare Sterile Gauze 4x4", "Sterile Gauze Pads, 4 x 4 Inch", "DEMO-MED-SUP-003", "Medical Cabinet A - Bin 3", 10, 20, 15D, 120D, "Pack", 100, "DEMO-SUP-BATCH-003"),
            New DemoMedicalSupplySeed("DemoCare Cotton Balls 100g", "Absorbent Cotton Balls, 100 g", "DEMO-MED-SUP-004", "Medical Cabinet A - Bin 4", 24, 24, 45D, 900D, "Pack", 120, "DEMO-SUP-BATCH-004"),
            New DemoMedicalSupplySeed("DemoCare Medical Tape 1in", "Medical Adhesive Tape, 1 Inch", "DEMO-MED-SUP-005", "Medical Cabinet A - Bin 5", 12, 12, 25D, 240D, "Roll", 120, "DEMO-SUP-BATCH-005"),
            New DemoMedicalSupplySeed("DemoCare Elastic Bandage 3in", "Elastic Bandage, 3 Inch", "DEMO-MED-SUP-006", "Medical Cabinet A - Bin 6", 10, 10, 65D, 600D, "Roll", 60, "DEMO-SUP-BATCH-006"),
            New DemoMedicalSupplySeed("DemoCare Syringe 5mL", "Disposable Syringe with Needle, 5 mL", "DEMO-MED-SUP-007", "Medical Cabinet B - Bin 1", 100, 100, 5D, 450D, "Piece", 500, "DEMO-SUP-BATCH-007"),
            New DemoMedicalSupplySeed("DemoCare Wooden Tongue Depressor", "Wooden Tongue Depressor", "DEMO-MED-SUP-008", "Medical Cabinet B - Bin 2", 100, 100, 1D, 75D, "Piece", 300, "DEMO-SUP-BATCH-008"),
            New DemoMedicalSupplySeed("DemoCare Digital Thermometer", "Digital Clinical Thermometer", "DEMO-MED-SUP-009", "Medical Cabinet B - Bin 3", 20, 10, 120D, 2100D, "Piece", 40, "DEMO-SUP-BATCH-009"),
            New DemoMedicalSupplySeed("DemoCare Surgical Cap", "Disposable Surgical Cap", "DEMO-MED-SUP-010", "Medical Cabinet B - Bin 4", 100, 100, 3D, 250D, "Piece", 400, "DEMO-SUP-BATCH-010")
        }

        Const insertProduct = "INSERT INTO product (category_ID, supplier_ID, brand_name, generic_name, CPR_number, item_placement, quantity_per_box, units_per_blister, reorder_point, retail_price, wholesale_price_per_box, dosage_strength, unit_of_measure, manufacturer_name) " &
                              "SELECT @categoryId, @supplierId, @brand, @generic, @cpr, @placement, @qtyPerBox, 0, @reorder, @retail, @wholesale, 'N/A', @unit, 'DemoCare Supplies' " &
                              "WHERE NOT EXISTS (SELECT 1 FROM product WHERE CPR_number = @cpr)"
        Const insertBatch = "INSERT INTO inventory_batch (product_ID, batch_no, expiry_date, quantity_received, quantity_remaining, date_received, supplier_ID) " &
                            "SELECT @productId, @batchNo, '2030-12-31', @stock, @stock, CURDATE(), @supplierId " &
                            "WHERE NOT EXISTS (SELECT 1 FROM inventory_batch WHERE product_ID = @productId AND batch_no = @batchNo)"
        For Each item In demoItems
            Using command As New MySqlCommand(insertProduct, conn)
                command.Parameters.AddWithValue("@categoryId", categoryId)
                command.Parameters.AddWithValue("@supplierId", supplierId)
                command.Parameters.AddWithValue("@brand", item.BrandName)
                command.Parameters.AddWithValue("@generic", item.GenericName)
                command.Parameters.AddWithValue("@cpr", item.CprNumber)
                command.Parameters.AddWithValue("@placement", item.ItemPlacement)
                command.Parameters.AddWithValue("@qtyPerBox", item.QuantityPerBox)
                command.Parameters.AddWithValue("@reorder", item.ReorderPoint)
                command.Parameters.AddWithValue("@retail", item.RetailPrice)
                command.Parameters.AddWithValue("@wholesale", item.WholesalePrice)
                command.Parameters.AddWithValue("@unit", item.Unit)
                command.ExecuteNonQuery()
            End Using

            Dim productId As Integer
            Using command As New MySqlCommand("SELECT product_ID FROM product WHERE CPR_number = @cpr LIMIT 1", conn)
                command.Parameters.AddWithValue("@cpr", item.CprNumber)
                productId = Convert.ToInt32(command.ExecuteScalar())
            End Using

            Using command As New MySqlCommand(insertBatch, conn)
                command.Parameters.AddWithValue("@productId", productId)
                command.Parameters.AddWithValue("@batchNo", item.BatchNumber)
                command.Parameters.AddWithValue("@stock", item.StockQuantity)
                command.Parameters.AddWithValue("@supplierId", supplierId)
                command.ExecuteNonQuery()
            End Using

            Using command As New MySqlCommand("UPDATE product SET stock_quantity = (SELECT COALESCE(SUM(quantity_remaining), 0) FROM inventory_batch WHERE product_ID = @productId) WHERE product_ID = @productId", conn)
                command.Parameters.AddWithValue("@productId", productId)
                command.ExecuteNonQuery()
            End Using
        Next

        demoMedicalSuppliesSeeded = True
    End Sub

    Private Shared Sub SeedDemoMedicalSupplyCategories(conn As MySqlConnection)
        If demoMedicalSupplyCategoriesSeeded Then Return

        Dim parentCategoryId As Integer
        Dim createdByUserId As Integer
        Using command As New MySqlCommand("SELECT category_ID, created_by FROM product_category WHERE category_name = 'Medical Supply' AND parent_category_id IS NULL ORDER BY category_ID LIMIT 1", conn)
            Using reader = command.ExecuteReader()
                If Not reader.Read() Then Return
                parentCategoryId = Convert.ToInt32(reader("category_ID"))
                createdByUserId = Convert.ToInt32(reader("created_by"))
            End Using
        End Using

        Dim categories As New List(Of DemoMedicalSupplyCategorySeed) From {
            New DemoMedicalSupplyCategorySeed("Personal Protective Equipment", "Masks, gloves, and protective wear", "MEDSUP-PPE", {"DEMO-MED-SUP-001", "DEMO-MED-SUP-002", "DEMO-MED-SUP-010"}),
            New DemoMedicalSupplyCategorySeed("Wound Care and Dressings", "Gauze, cotton, tape, and bandages", "MEDSUP-WOUND", {"DEMO-MED-SUP-003", "DEMO-MED-SUP-004", "DEMO-MED-SUP-005", "DEMO-MED-SUP-006"}),
            New DemoMedicalSupplyCategorySeed("Injection Supplies", "Syringes and injection accessories", "MEDSUP-INJECTION", {"DEMO-MED-SUP-007"}),
            New DemoMedicalSupplyCategorySeed("Diagnostic Equipment", "Basic diagnostic devices", "MEDSUP-DIAGNOSTIC", {"DEMO-MED-SUP-009"}),
            New DemoMedicalSupplyCategorySeed("Examination Supplies", "Tongue depressors and examination consumables", "MEDSUP-EXAM", {"DEMO-MED-SUP-008"})
        }

        Const insertCategory = "INSERT INTO product_category (created_by, category_name, prescription_required, category_desc, category_code, is_active, parent_category_id) " &
                               "SELECT @createdBy, @name, 0, @description, @code, 1, @parentId " &
                               "WHERE NOT EXISTS (SELECT 1 FROM product_category WHERE category_code = @code)"
        Const getCategoryId = "SELECT category_ID FROM product_category WHERE category_code = @code LIMIT 1"
        Const updateProductCategory = "UPDATE product SET category_ID = @categoryId WHERE CPR_number = @cpr"

        For Each category In categories
            Using command As New MySqlCommand(insertCategory, conn)
                command.Parameters.AddWithValue("@createdBy", createdByUserId)
                command.Parameters.AddWithValue("@name", category.Name)
                command.Parameters.AddWithValue("@description", category.Description)
                command.Parameters.AddWithValue("@code", category.Code)
                command.Parameters.AddWithValue("@parentId", parentCategoryId)
                command.ExecuteNonQuery()
            End Using

            Dim categoryId As Integer
            Using command As New MySqlCommand(getCategoryId, conn)
                command.Parameters.AddWithValue("@code", category.Code)
                categoryId = Convert.ToInt32(command.ExecuteScalar())
            End Using

            For Each cprNumber In category.CprNumbers
                Using command As New MySqlCommand(updateProductCategory, conn)
                    command.Parameters.AddWithValue("@categoryId", categoryId)
                    command.Parameters.AddWithValue("@cpr", cprNumber)
                    command.ExecuteNonQuery()
                End Using
            Next
        Next

        demoMedicalSupplyCategoriesSeeded = True
    End Sub

    Private Shared Sub SeedLegacyStockBatches(conn As MySqlConnection)
        If legacyStockBatchesSeeded Then Return

        Const insertLegacyBatches = "INSERT INTO inventory_batch (product_ID, batch_no, expiry_date, quantity_received, quantity_remaining, date_received, supplier_ID) " &
                                    "SELECT p.product_ID, CONCAT('LEGACY-DEMO-', p.product_ID), DATE_ADD(CURDATE(), INTERVAL 4 YEAR), p.stock_quantity, p.stock_quantity, CURDATE(), p.supplier_ID " &
                                    "FROM product p WHERE p.stock_quantity > 0 AND NOT EXISTS (SELECT 1 FROM inventory_batch b WHERE b.product_ID = p.product_ID)"
        Using command As New MySqlCommand(insertLegacyBatches, conn)
            command.ExecuteNonQuery()
        End Using

        Const insertExpiredDemoBatch = "INSERT INTO inventory_batch (product_ID, batch_no, expiry_date, quantity_received, quantity_remaining, date_received, supplier_ID) " &
                                       "SELECT p.product_ID, 'DEMO-SUP-EXPIRED-003', DATE_SUB(CURDATE(), INTERVAL 30 DAY), 10, 10, DATE_SUB(CURDATE(), INTERVAL 180 DAY), p.supplier_ID " &
                                       "FROM product p WHERE p.CPR_number = 'DEMO-MED-SUP-003' " &
                                       "AND NOT EXISTS (SELECT 1 FROM inventory_batch b WHERE b.product_ID = p.product_ID AND b.batch_no = 'DEMO-SUP-EXPIRED-003')"
        Using command As New MySqlCommand(insertExpiredDemoBatch, conn)
            command.ExecuteNonQuery()
        End Using

        Const synchronizeStock = "UPDATE product p SET p.stock_quantity = (SELECT COALESCE(SUM(b.quantity_remaining), 0) FROM inventory_batch b WHERE b.product_ID = p.product_ID) " &
                                 "WHERE p.CPR_number = 'DEMO-MED-SUP-003'"
        Using command As New MySqlCommand(synchronizeStock, conn)
            command.ExecuteNonQuery()
        End Using

        legacyStockBatchesSeeded = True
    End Sub

    Private NotInheritable Class DemoMedicalSupplyCategorySeed
        Public ReadOnly Name As String
        Public ReadOnly Description As String
        Public ReadOnly Code As String
        Public ReadOnly CprNumbers As String()

        Public Sub New(name As String, description As String, code As String, cprNumbers As String())
            Me.Name = name
            Me.Description = description
            Me.Code = code
            Me.CprNumbers = cprNumbers
        End Sub
    End Class

    Private NotInheritable Class DemoMedicalSupplySeed
        Public ReadOnly BrandName As String
        Public ReadOnly GenericName As String
        Public ReadOnly CprNumber As String
        Public ReadOnly ItemPlacement As String
        Public ReadOnly QuantityPerBox As Integer
        Public ReadOnly ReorderPoint As Integer
        Public ReadOnly RetailPrice As Decimal
        Public ReadOnly WholesalePrice As Decimal
        Public ReadOnly Unit As String
        Public ReadOnly StockQuantity As Integer
        Public ReadOnly BatchNumber As String

        Public Sub New(brandName As String, genericName As String, cprNumber As String, itemPlacement As String, quantityPerBox As Integer, reorderPoint As Integer, retailPrice As Decimal, wholesalePrice As Decimal, unit As String, stockQuantity As Integer, batchNumber As String)
            Me.BrandName = brandName
            Me.GenericName = genericName
            Me.CprNumber = cprNumber
            Me.ItemPlacement = itemPlacement
            Me.QuantityPerBox = quantityPerBox
            Me.ReorderPoint = reorderPoint
            Me.RetailPrice = retailPrice
            Me.WholesalePrice = wholesalePrice
            Me.Unit = unit
            Me.StockQuantity = stockQuantity
            Me.BatchNumber = batchNumber
        End Sub
    End Class
    Public Sub AddProduct(categoryId As Integer, supplierId As Integer, brandName As String, genericName As String, cprNumber As String, qtyPerBox As Integer, reorderPoint As Integer, retailPrice As Decimal, wholesalePrice As Decimal, dosageStrength As String, unitOfMeasure As String, manufacturerName As String, Optional itemPlacement As String = "Unassigned", Optional unitsPerBlister As Integer = 0)
        Try
            Using conn = GetConnection()
                conn.Open()
                EnsureItemPlacementColumn(conn)
                SeedItemPlacementDemoData(conn)
                EnsureBlisterPackColumn(conn)
                Dim query As String = "INSERT INTO product (category_ID, supplier_ID, brand_name, generic_name, CPR_number, item_placement, quantity_per_box, units_per_blister, reorder_point, retail_price, wholesale_price_per_box, dosage_strength, unit_of_measure, manufacturer_name) " &
                                      "VALUES (@cat, @sup, @brand, @gen, @cpr, @placement, @qty, @blister, @reorder, @ret, @whole, @dos, @unit, @mfg)"

                Using cmd As New MySqlCommand(query, conn)
                    cmd.Parameters.AddWithValue("@cat", categoryId)
                    cmd.Parameters.AddWithValue("@sup", supplierId)
                    cmd.Parameters.AddWithValue("@brand", brandName)
                    cmd.Parameters.AddWithValue("@gen", genericName)
                    cmd.Parameters.AddWithValue("@cpr", cprNumber)
                    cmd.Parameters.AddWithValue("@placement", If(String.IsNullOrWhiteSpace(itemPlacement), "Unassigned", itemPlacement.Trim()))
                    cmd.Parameters.AddWithValue("@qty", qtyPerBox)
                    cmd.Parameters.AddWithValue("@blister", If(IsBlisterEligibleUnit(unitOfMeasure), Math.Max(0, unitsPerBlister), 0))
                    cmd.Parameters.AddWithValue("@reorder", reorderPoint)
                    cmd.Parameters.AddWithValue("@ret", retailPrice)
                    cmd.Parameters.AddWithValue("@whole", wholesalePrice)
                    cmd.Parameters.AddWithValue("@dos", dosageStrength)
                    cmd.Parameters.AddWithValue("@unit", unitOfMeasure)
                    cmd.Parameters.AddWithValue("@mfg", manufacturerName)

                    cmd.ExecuteNonQuery()
                End Using
            End Using
        Catch ex As Exception
            MsgBox("Failed to add product: " & ex.Message, MsgBoxStyle.Critical, "Create Error")
        End Try
    End Sub

    Public Function GetProducts(Optional searchKeyword As String = "", Optional includeInactive As Boolean = True) As DataTable
        Dim dt As New DataTable()
        Try
            Using conn = GetConnection()
                conn.Open()
                EnsureItemPlacementColumn(conn)
                SeedItemPlacementDemoData(conn)
                EnsureBlisterPackColumn(conn)
                SeedDemoMedicalSupplies(conn)
                SeedDemoMedicalSupplyCategories(conn)
                SeedLegacyStockBatches(conn)
                Dim query As String = "SELECT p.product_ID AS 'ID', " &
                                  "COALESCE(NULLIF(p.item_placement, ''), 'Unassigned') AS 'Item Placement', " &
                                  "c.category_name AS 'Category', " &
                                  "COALESCE(parent.category_name, c.category_name) AS 'Parent Category', " &
                                  "s.company_name AS 'Supplier', " &
                                  "p.brand_name AS 'Brand Name', " &
                                  "p.generic_name AS 'Generic Name', " &
                                  "p.CPR_number AS 'CPR Number', " &
                                  "p.quantity_per_box AS 'Qty/Box', " &
                                  "p.units_per_blister AS 'Units/Blister', " &
                                  "COALESCE(ib.total_stock, 0) AS 'Stock Quantity', " &
                                  "ib.earliest_expiry AS 'Expiry Date', " &
                                  "p.reorder_point AS 'Reorder Point', " &
                                  "p.retail_price AS 'Retail Price', " &
                                  "p.wholesale_price_per_box AS 'Wholesale Price', " &
                                  "p.dosage_strength AS 'Dosage', " &
                                  "p.unit_of_measure AS 'Unit', " &
                                  "p.manufacturer_name AS 'Manufacturer', " &
                                  "p.is_active AS 'Active', " &
                                  "c.prescription_required AS 'Prescription Required', " &
                                  "p.date_added AS 'Date Added' " &
                                  "FROM product p " &
                                  "INNER JOIN product_category c ON p.category_ID = c.category_ID " &
                                  "LEFT JOIN product_category parent ON c.parent_category_id = parent.category_ID " &
                                  "INNER JOIN supplier s ON p.supplier_ID = s.supplier_ID " &
                                  "LEFT JOIN ( " &
                                  "    SELECT product_ID, " &
                                  "           SUM(quantity_remaining) AS total_stock, " &
                                  "           MIN(CASE WHEN quantity_remaining > 0 THEN expiry_date END) AS earliest_expiry " &
                                  "    FROM inventory_batch " &
                                  "    GROUP BY product_ID " &
                                  ") ib ON ib.product_ID = p.product_ID"

                Dim conditions As New List(Of String)
                If Not includeInactive Then conditions.Add("p.is_active = 1")
                If Not String.IsNullOrEmpty(searchKeyword) Then conditions.Add("(p.brand_name LIKE @search OR p.generic_name LIKE @search OR p.CPR_number LIKE @search OR p.item_placement LIKE @search)")
                If conditions.Count > 0 Then query &= " WHERE " & String.Join(" AND ", conditions)

                Using cmd As New MySqlCommand(query, conn)
                    If Not String.IsNullOrEmpty(searchKeyword) Then
                        cmd.Parameters.AddWithValue("@search", "%" & searchKeyword & "%")
                    End If

                    Using da As New MySqlDataAdapter(cmd)
                        da.Fill(dt)
                    End Using
                End Using
            End Using
        Catch ex As Exception
            If LiveSyncService.SuppressErrorDialogs Then
                Throw
            End If
            MsgBox("Failed to load inventory: " & ex.Message, MsgBoxStyle.Critical, "Read Error")
        End Try
        Return dt
    End Function

    Public Function GetDashboardInventoryMetrics(nearExpiryDays As Integer) As DashboardInventoryMetrics
        Dim metrics As New DashboardInventoryMetrics()
        Dim safeDays = Math.Max(1, nearExpiryDays)

        Using conn = GetConnection()
            conn.Open()
            Const query As String =
                "SELECT " &
                "    COUNT(*) AS total_products, " &
                "    COALESCE(SUM(CASE WHEN COALESCE(ib.total_stock, 0) <= COALESCE(p.reorder_point, 0) THEN 1 ELSE 0 END), 0) AS low_stock_count, " &
                "    COALESCE(SUM(CASE WHEN ib.earliest_expiry IS NOT NULL AND ib.earliest_expiry <= CURDATE() THEN 1 ELSE 0 END), 0) AS expired_count, " &
                "    COALESCE(SUM(CASE WHEN ib.earliest_expiry IS NOT NULL AND ib.earliest_expiry > CURDATE() AND ib.earliest_expiry <= DATE_ADD(CURDATE(), INTERVAL @nearDays DAY) THEN 1 ELSE 0 END), 0) AS near_expiry_count " &
                "FROM product p " &
                "INNER JOIN product_category c ON p.category_ID = c.category_ID " &
                "INNER JOIN supplier s ON p.supplier_ID = s.supplier_ID " &
                "LEFT JOIN ( " &
                "    SELECT product_ID, " &
                "           SUM(quantity_remaining) AS total_stock, " &
                "           MIN(CASE WHEN quantity_remaining > 0 THEN expiry_date END) AS earliest_expiry " &
                "    FROM inventory_batch " &
                "    GROUP BY product_ID " &
                ") ib ON ib.product_ID = p.product_ID"

            Using cmd As New MySqlCommand(query, conn)
                cmd.Parameters.AddWithValue("@nearDays", safeDays)
                Using reader = cmd.ExecuteReader()
                    If reader.Read() Then
                        metrics.TotalProducts = If(reader.IsDBNull(0), 0, Convert.ToInt32(reader.GetValue(0)))
                        metrics.LowStockCount = If(reader.IsDBNull(1), 0, Convert.ToInt32(reader.GetValue(1)))
                        metrics.ExpiredCount = If(reader.IsDBNull(2), 0, Convert.ToInt32(reader.GetValue(2)))
                        metrics.NearExpiryCount = If(reader.IsDBNull(3), 0, Convert.ToInt32(reader.GetValue(3)))
                    End If
                End Using
            End Using
        End Using

        Return metrics
    End Function

    Public Function GetStaffInventorySummary(productId As Integer, nearExpiryDays As Integer) As DataTable
        If productId <= 0 Then Throw New ArgumentOutOfRangeException(NameOf(productId))
        If nearExpiryDays < 1 OrElse nearExpiryDays > 3650 Then Throw New ArgumentOutOfRangeException(NameOf(nearExpiryDays))

        Dim summary As New DataTable()
        Using connection = GetConnection()
            connection.Open()
            Dim allocationTrackingEnabled = BatchControlRepository.IsMigrationApplied(connection, Nothing)
            Dim reservedQuantity = "0"
            If allocationTrackingEnabled Then
                reservedQuantity = "COALESCE((SELECT SUM(q.quantity) FROM inventory_batch_quarantines q WHERE q.batch_id = ib.batch_id AND q.status = 'Active'), 0) + " &
                                   "COALESCE((SELECT SUM(a.quantity) FROM inventory_batch_actions a WHERE a.batch_id = ib.batch_id AND a.status = 'Pending'), 0)"
            End If

            Dim eligibleQuantity = "GREATEST(0, ib.quantity_remaining - (" & reservedQuantity & "))"
            Dim saleableTotal = "COALESCE((SELECT SUM(" & eligibleQuantity & ") FROM inventory_batch ib " &
                                 "WHERE ib.product_ID = p.product_ID AND ib.quantity_remaining > 0 AND ib.expiry_date > CURDATE()), 0)"
            Dim expiredTotal = "COALESCE((SELECT SUM(ib.quantity_remaining) FROM inventory_batch ib " &
                                "WHERE ib.product_ID = p.product_ID AND ib.quantity_remaining > 0 AND ib.expiry_date <= CURDATE()), 0)"
            Dim batchEligibleQuantity = If(allocationTrackingEnabled, eligibleQuantity, "ib.quantity_remaining")
            Dim query = "SELECT p.product_ID AS 'Product ID', p.brand_name AS 'Medicine Name', " &
                        "p.reorder_point AS 'Reorder Point', " &
                        "CASE WHEN p.is_active = 1 THEN " & saleableTotal & " ELSE 0 END AS 'Saleable Quantity', " &
                        expiredTotal & " AS 'Expired Quantity', " &
                        "ib.batch_no AS 'Batch Number', ib.expiry_date AS 'Expiry Date', " &
                        "DATEDIFF(ib.expiry_date, CURDATE()) AS 'Days Remaining', " &
                        batchEligibleQuantity & " AS 'Near-Expiry Quantity' " &
                        "FROM product p LEFT JOIN inventory_batch ib ON ib.product_ID = p.product_ID " &
                        "AND ib.quantity_remaining > 0 AND ib.expiry_date > CURDATE() " &
                        "AND DATEDIFF(ib.expiry_date, CURDATE()) <= @days " &
                        "AND " & batchEligibleQuantity & " > 0 " &
                        "WHERE p.product_ID = @productId ORDER BY ib.expiry_date, ib.batch_id"
            Using command As New MySqlCommand(query, connection)
                command.Parameters.AddWithValue("@days", nearExpiryDays)
                command.Parameters.AddWithValue("@productId", productId)
                Using adapter As New MySqlDataAdapter(command)
                    adapter.Fill(summary)
                End Using
            End Using
        End Using
        Return summary
    End Function

    Public Function GetActiveSuppliers() As DataTable
        Dim dt As New DataTable()
        Using conn = GetConnection()
            conn.Open()
            Const query = "SELECT supplier_ID, company_name FROM supplier WHERE is_active = 1 ORDER BY company_name"
            Using cmd As New MySqlCommand(query, conn)
                Using da As New MySqlDataAdapter(cmd)
                    da.Fill(dt)
                End Using
            End Using
        End Using
        Return dt
    End Function

    Public Function GetActiveCategories() As DataTable
        Dim dt As New DataTable()
        Using conn = GetConnection()
            conn.Open()
            Const query = "SELECT c.category_ID, CONCAT(COALESCE(CONCAT(p.category_name, ' - '), ''), c.category_name) AS display_name " &
                          "FROM product_category c " &
                          "LEFT JOIN product_category p ON c.parent_category_id = p.category_ID " &
                          "WHERE c.is_active = 1 AND c.parent_category_id IS NOT NULL " &
                          "ORDER BY display_name"
            Using cmd As New MySqlCommand(query, conn)
                Using da As New MySqlDataAdapter(cmd)
                    da.Fill(dt)
                End Using
            End Using
        End Using
        Return dt
    End Function

    Public Sub UpdateItemPlacement(productId As Integer, itemPlacement As String)
        If productId <= 0 Then Throw New ArgumentOutOfRangeException(NameOf(productId))
        Using conn = GetConnection()
            conn.Open()
            EnsureItemPlacementColumn(conn)
            Const query = "UPDATE product SET item_placement = @placement WHERE product_ID = @id"
            Using cmd As New MySqlCommand(query, conn)
                cmd.Parameters.AddWithValue("@placement", If(String.IsNullOrWhiteSpace(itemPlacement), "Unassigned", itemPlacement.Trim()))
                cmd.Parameters.AddWithValue("@id", productId)
                cmd.ExecuteNonQuery()
            End Using
        End Using
    End Sub

    Public Sub RestockProductBatch(productId As Integer,
                                   batchNo As String,
                                   expiryDate As Date,
                                   quantityAdded As Integer,
                                   supplierId As Integer?,
                                   Optional itemPlacement As String = Nothing)
        If productId <= 0 Then Throw New ArgumentOutOfRangeException(NameOf(productId))
        If String.IsNullOrWhiteSpace(batchNo) Then Throw New ArgumentException("Batch number is required.", NameOf(batchNo))
        If quantityAdded < 1 Then Throw New ArgumentOutOfRangeException(NameOf(quantityAdded), "Restock quantity must be at least 1.")
        If expiryDate.Date <= Date.Today Then Throw New ArgumentException("Expiry date must be in the future.", NameOf(expiryDate))

        ExecuteWithRetry(
            Sub()
                Using conn = GetConnection()
                    conn.Open()
                    EnsureItemPlacementColumn(conn)
                    Using tx = conn.BeginTransaction()
                        Try
                            ' Lock product row first to keep lock ordering consistent with SaveSale across devices.
                            Using lockCmd As New MySqlCommand("SELECT product_ID FROM product WHERE product_ID = @productId FOR UPDATE", conn, tx)
                                lockCmd.Parameters.AddWithValue("@productId", productId)
                                Dim found = lockCmd.ExecuteScalar()
                                If found Is Nothing OrElse Convert.IsDBNull(found) Then
                                    Throw New InvalidOperationException("The selected product no longer exists.")
                                End If
                            End Using

                            Const insertBatch = "INSERT INTO inventory_batch (product_ID, batch_no, expiry_date, quantity_received, quantity_remaining, date_received, supplier_ID) " &
                                                "VALUES (@productId, @batchNo, @expiryDate, @qty, @qty, CURDATE(), @supplierId)"
                            Using cmd As New MySqlCommand(insertBatch, conn, tx)
                                cmd.Parameters.AddWithValue("@productId", productId)
                                cmd.Parameters.AddWithValue("@batchNo", batchNo.Trim().ToUpperInvariant())
                                cmd.Parameters.AddWithValue("@expiryDate", expiryDate.Date)
                                cmd.Parameters.AddWithValue("@qty", quantityAdded)
                                cmd.Parameters.AddWithValue("@supplierId", If(supplierId.HasValue AndAlso supplierId.Value > 0, CType(supplierId.Value, Object), DBNull.Value))
                                cmd.ExecuteNonQuery()
                            End Using

                            Const syncStock = "UPDATE product SET stock_quantity = " &
                                              "(SELECT COALESCE(SUM(quantity_remaining), 0) FROM inventory_batch WHERE product_ID = @productId) " &
                                              "WHERE product_ID = @productId"
                            Using cmd As New MySqlCommand(syncStock, conn, tx)
                                cmd.Parameters.AddWithValue("@productId", productId)
                                cmd.ExecuteNonQuery()
                            End Using

                            If itemPlacement IsNot Nothing Then
                                Const updatePlacement = "UPDATE product SET item_placement = @placement WHERE product_ID = @productId"
                                Using cmd As New MySqlCommand(updatePlacement, conn, tx)
                                    cmd.Parameters.AddWithValue("@placement", If(String.IsNullOrWhiteSpace(itemPlacement), "Unassigned", itemPlacement.Trim()))
                                    cmd.Parameters.AddWithValue("@productId", productId)
                                    cmd.ExecuteNonQuery()
                                End Using
                            End If

                            tx.Commit()
                        Catch
                            Try
                                tx.Rollback()
                            Catch
                            End Try
                            Throw
                        End Try
                    End Using
                End Using
            End Sub)
    End Sub

    Public Sub UpdateUnitsPerBlister(productId As Integer, unitsPerBlister As Integer)
        If productId <= 0 Then Throw New ArgumentOutOfRangeException(NameOf(productId))
        If unitsPerBlister < 0 Then Throw New ArgumentOutOfRangeException(NameOf(unitsPerBlister))
        Using conn = GetConnection()
            conn.Open()
            EnsureBlisterPackColumn(conn)
            Const unitQuery = "SELECT unit_of_measure FROM product WHERE product_ID = @id LIMIT 1"
            Dim unitValue As String = Nothing
            Using unitCommand As New MySqlCommand(unitQuery, conn)
                unitCommand.Parameters.AddWithValue("@id", productId)
                Dim result = unitCommand.ExecuteScalar()
                If result Is Nothing OrElse Convert.IsDBNull(result) Then Throw New InvalidOperationException("The selected product no longer exists.")
                unitValue = Convert.ToString(result)
            End Using
            If unitsPerBlister > 0 AndAlso Not IsBlisterEligibleUnit(unitValue) Then
                Throw New InvalidOperationException("Blister packs are only available for tablets, capsules, caplets, lozenges, and effervescent tablets.")
            End If
            Const query = "UPDATE product SET units_per_blister = @units WHERE product_ID = @id"
            Using cmd As New MySqlCommand(query, conn)
                cmd.Parameters.AddWithValue("@units", unitsPerBlister)
                cmd.Parameters.AddWithValue("@id", productId)
                cmd.ExecuteNonQuery()
            End Using
        End Using
    End Sub
    Public Sub UpdatePrices(productId As Integer, newRetailPrice As Decimal, newWholesalePrice As Decimal)
        Try
            Using conn = GetConnection()
                conn.Open()
                Dim query As String = "UPDATE product SET retail_price = @ret, wholesale_price_per_box = @whole WHERE product_ID = @id"

                Using cmd As New MySqlCommand(query, conn)
                    cmd.Parameters.AddWithValue("@ret", newRetailPrice)
                    cmd.Parameters.AddWithValue("@whole", newWholesalePrice)
                    cmd.Parameters.AddWithValue("@id", productId)

                    cmd.ExecuteNonQuery()
                End Using
            End Using
        Catch ex As Exception
            MsgBox("Failed to update prices: " & ex.Message, MsgBoxStyle.Critical, "Update Error")
        End Try
    End Sub

    Public Sub ArchiveProduct(productId As Integer)
        Try
            Using conn = GetConnection()
                conn.Open()
                Dim query As String = "UPDATE product SET is_active = 0 WHERE product_ID = @id"

                Using cmd As New MySqlCommand(query, conn)
                    cmd.Parameters.AddWithValue("@id", productId)
                    cmd.ExecuteNonQuery()
                End Using
            End Using
        Catch ex As Exception
            MsgBox("Failed to archive product: " & ex.Message, MsgBoxStyle.Critical, "Delete Error")
        End Try
    End Sub

    Public Function GetProductBatches(productId As Integer) As DataTable
        Dim batches As New DataTable()
        Using connection = GetConnection()
            connection.Open()
            Const query As String = "SELECT batch_id AS 'Batch ID', batch_no AS 'Batch No', expiry_date AS 'Expiry Date', quantity_remaining AS 'Remaining' " &
                                    "FROM inventory_batch WHERE product_ID = @id ORDER BY expiry_date, batch_id"
            Using command As New MySqlCommand(query, connection)
                command.Parameters.AddWithValue("@id", productId)
                Using adapter As New MySqlDataAdapter(command)
                    adapter.Fill(batches)
                End Using
            End Using
        End Using
        Return batches
    End Function

    Public Function DisposeExpiredBatch(batchId As Long) As Integer
        If batchId <= 0 Then Throw New ArgumentOutOfRangeException(NameOf(batchId))
        If Not BatchControlRepository.IsAuthorizedUser() Then
            Throw New UnauthorizedAccessException("Only Admin and Super Admin users can dispose expired stock.")
        End If

        Using connection = GetConnection()
            connection.Open()
            EnsureInventoryDisposalsTable(connection, True)
            Using transaction = connection.BeginTransaction()
                Try
                    Dim productId As Integer
                    Using findCommand As New MySqlCommand("SELECT product_ID FROM inventory_batch WHERE batch_id = @batchId", connection, transaction)
                        findCommand.Parameters.AddWithValue("@batchId", batchId)
                        Dim result = findCommand.ExecuteScalar()
                        If result Is Nothing OrElse Convert.IsDBNull(result) Then Throw New InvalidOperationException("The selected batch no longer exists.")
                        productId = Convert.ToInt32(result)
                    End Using

                    ' Keep the same product-before-batch lock order used by sales and restocking.
                    Using lockCommand As New MySqlCommand("SELECT product_ID FROM product WHERE product_ID = @productId FOR UPDATE", connection, transaction)
                        lockCommand.Parameters.AddWithValue("@productId", productId)
                        If lockCommand.ExecuteScalar() Is Nothing Then Throw New InvalidOperationException("The selected product no longer exists.")
                    End Using

                    Dim batchNo As String = Nothing
                    Dim brandName As String = Nothing
                    Dim genericName As String = Nothing
                    Dim unit As String = Nothing
                    Dim expiryDate As DateTime
                    Dim quantity As Integer
                    Dim quantityPerBox As Integer
                    Const batchQuery As String = "SELECT b.batch_no, b.expiry_date, b.quantity_remaining, p.brand_name, p.generic_name, p.unit_of_measure, p.quantity_per_box " &
                                                 "FROM inventory_batch b INNER JOIN product p ON p.product_ID = b.product_ID " &
                                                 "WHERE b.batch_id = @batchId FOR UPDATE"
                    Using batchCommand As New MySqlCommand(batchQuery, connection, transaction)
                        batchCommand.Parameters.AddWithValue("@batchId", batchId)
                        Using reader = batchCommand.ExecuteReader()
                            If Not reader.Read() Then Throw New InvalidOperationException("The selected batch no longer exists.")
                            batchNo = Convert.ToString(reader("batch_no"))
                            expiryDate = Convert.ToDateTime(reader("expiry_date")).Date
                            quantity = Convert.ToInt32(reader("quantity_remaining"))
                            brandName = Convert.ToString(reader("brand_name"))
                            genericName = Convert.ToString(reader("generic_name"))
                            unit = If(reader.IsDBNull(reader.GetOrdinal("unit_of_measure")), "unit", Convert.ToString(reader("unit_of_measure")))
                            quantityPerBox = Math.Max(1, Convert.ToInt32(reader("quantity_per_box")))
                        End Using
                    End Using

                    If expiryDate > Date.Today Then Throw New InvalidOperationException("Only expired batches can be disposed.")
                    If quantity <= 0 Then Throw New InvalidOperationException("This batch has no remaining stock to dispose.")

                    Const insertDisposal As String = "INSERT INTO inventory_disposals (batch_id, product_id, brand_name, generic_name, batch_no, quantity_disposed, quantity_per_box_snapshot, unit, expiry_date, disposed_by_user_id, disposed_by_name) " &
                                                    "VALUES (@batchId, @productId, @brandName, @genericName, @batchNo, @quantity, @quantityPerBox, @unit, @expiryDate, @userId, @userName)"
                    Using insertCommand As New MySqlCommand(insertDisposal, connection, transaction)
                        insertCommand.Parameters.AddWithValue("@batchId", batchId)
                        insertCommand.Parameters.AddWithValue("@productId", productId)
                        insertCommand.Parameters.AddWithValue("@brandName", brandName)
                        insertCommand.Parameters.AddWithValue("@genericName", genericName)
                        insertCommand.Parameters.AddWithValue("@batchNo", batchNo)
                        insertCommand.Parameters.AddWithValue("@quantity", quantity)
                        insertCommand.Parameters.AddWithValue("@quantityPerBox", quantityPerBox)
                        insertCommand.Parameters.AddWithValue("@unit", unit)
                        insertCommand.Parameters.AddWithValue("@expiryDate", expiryDate)
                        insertCommand.Parameters.AddWithValue("@userId", CurrentUserID)
                        insertCommand.Parameters.AddWithValue("@userName", CurrentFullName)
                        insertCommand.ExecuteNonQuery()
                    End Using

                    Using updateBatch As New MySqlCommand("UPDATE inventory_batch SET quantity_remaining = 0 WHERE batch_id = @batchId", connection, transaction)
                        updateBatch.Parameters.AddWithValue("@batchId", batchId)
                        updateBatch.ExecuteNonQuery()
                    End Using
                    Const syncStock As String = "UPDATE product SET stock_quantity = (SELECT COALESCE(SUM(quantity_remaining), 0) FROM inventory_batch WHERE product_ID = @productId) WHERE product_ID = @productId"
                    Using syncCommand As New MySqlCommand(syncStock, connection, transaction)
                        syncCommand.Parameters.AddWithValue("@productId", productId)
                        syncCommand.ExecuteNonQuery()
                    End Using

                    transaction.Commit()
                    Return quantity
                Catch
                    Try
                        transaction.Rollback()
                    Catch
                    End Try
                    Throw
                End Try
            End Using
        End Using
    End Function

    Public Function VerifyUserPin(userId As Integer, pin As String) As Boolean
        Using connection = GetConnection()
            connection.Open()
            Const query As String = "SELECT pin_code FROM users WHERE user_id = @userId AND is_active = 1 LIMIT 1"
            Using command As New MySqlCommand(query, connection)
                command.Parameters.AddWithValue("@userId", userId)
                Dim storedValue = command.ExecuteScalar()
                If storedValue Is Nothing OrElse storedValue Is DBNull.Value Then Return False
                Return VerifyPassword(pin, Convert.ToString(storedValue))
            End Using
        End Using
    End Function

    Public Function SetProductActive(productId As Integer, isActive As Boolean) As Boolean
        Using connection = GetConnection()
            connection.Open()
            Const query As String = "UPDATE product SET is_active = @active WHERE product_ID = @id"
            Using command As New MySqlCommand(query, connection)
                command.Parameters.AddWithValue("@active", If(isActive, 1, 0))
                command.Parameters.AddWithValue("@id", productId)
                Return command.ExecuteNonQuery() > 0
            End Using
        End Using
    End Function

End Class

Public Class DashboardInventoryMetrics
    Public Property TotalProducts As Integer
    Public Property LowStockCount As Integer
    Public Property ExpiredCount As Integer
    Public Property NearExpiryCount As Integer
End Class






