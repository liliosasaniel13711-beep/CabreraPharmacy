-- Keep blister sales only for oral solid-dose products that can be dispensed by piece.
-- Applies to tablets, capsules, caplets, lozenges, and effervescent tablets.
UPDATE product
SET units_per_blister = 0
WHERE NOT (
    LOWER(COALESCE(unit_of_measure, '')) LIKE '%tablet%'
    OR LOWER(COALESCE(unit_of_measure, '')) LIKE '%capsule%'
    OR LOWER(COALESCE(unit_of_measure, '')) LIKE '%caplet%'
    OR LOWER(COALESCE(unit_of_measure, '')) LIKE '%lozenge%'
    OR LOWER(COALESCE(unit_of_measure, '')) LIKE '%effervescent tab%'
);
