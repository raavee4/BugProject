# StockFlow - QA findings

## Test summary

- **24 open findings:** 8 simple, 8 medium, 8 complex. Complexity estimates the investigation/repair scope, not business severity.
- **2 build blockers** and **22 reproduced runtime defects**.
- Environment: .NET 10 application, SQL Server LocalDB, Development HTTP pipeline. Runtime findings were verified before the two build blockers were introduced; Swagger loaded successfully at that point.
- Use **disposable local data only**. Some scenarios persist inconsistent stock or order records. Do not use production databases.
- No database schema changes accompany this exercise. An existing migrated practice database remains compatible once the build blockers are resolved.
- This report intentionally contains no source-file locations, root causes, or repair instructions.

## Reproduction conventions

Resolve S07 and S08 before runtime testing. Use Swagger at `/swagger` or `BugProject.http`. Except for M08, always use the latest returned `version` for updates/actions. Use active customers/products, unique names/emails/SKUs, and fresh products/orders for **each finding**. Provide valid required fields when using PUT.

Unless otherwise specified, set discount and tax to **0** to isolate findings from S06. Products start with no stock; receive units through `POST /api/inventory/{productId}/adjustments`. Reload resources after actions. Monetary examples use one implicit currency.

Findings can interact: retained lines can alter later fulfillment; failed confirmation can leave reservations; cancellation can strand or consume reservations. Do not reuse affected fixtures to judge another scenario.

## What counts as resolved

The examples below describe the original failures. These additional acceptance checks are practice requirements, not additional reported defects. Difficulty includes demonstrating that the repair holds beyond the original example.

- **Simple:** Reproduce each symptom and verify the expected result. For S04, also check zero results, a full page and a partial last page. For S05, compare the list with the inventory summary at, above and below a nonzero threshold once S03 is resolved.
- **Medium:** Include a small refactor for M01/M02 and another for M05/M06, keeping the public HTTP contracts unchanged. For M01/M02, combine name-only and SKU-only matches with category, active, inactive and omitted filters across two pages. Check both membership and counts. For M05/M06, submit a single edit that removes one line, changes another and adds a third. Reload, repeat with the latest version, then confirm. The resulting lines, totals and reservations must agree with the last request, with no duplicates.
- **Complex:** Verify the full workflow, not just the response. For C01, repeat the rejected confirmation before replenishing stock and retrying; only the successful attempt should affect balances or history. For C02/C07, keep a second confirmed order for a shared product and verify it can still ship after cancellation. For C03, reconcile each product's movements with physical and reserved balances across multiple shipments. For C04/C06/C08, compare the same order before and after catalog and customer edits, shipment and a repeat sales query. For C05, attempt a second edit from the original version; expect 409 with the newer data intact.

## Simple findings

### S01 - Category description disappears
- **Severity:** Low
- **Steps:** POST `/api/categories` with a unique name and `description: "Office supplies"`. GET the created category.
- **Expected:** Description remains `"Office supplies"`.
- **Actual:** Creation and reload return `description: null`.

### S02 - Customer phone number is discarded
- **Severity:** Low
- **Steps:** POST `/api/customers` with valid customer details and `phone: "+1-555-0100"`. Reload the customer.
- **Expected:** The phone number is preserved.
- **Actual:** `phone` is null.

### S03 - Product reorder setting is not saved
- **Severity:** Medium
- **Steps:** Create a product with `reorderLevel: 5`; reload it. Optionally PUT a different nonzero level and reload again.
- **Expected:** The requested reorder level is stored.
- **Actual:** `reorderLevel` is 0.

### S04 - Pagination reports no pages despite returned records
- **Severity:** Medium
- **Steps:** Create a uniquely named category. GET `/api/categories?search=<unique-name>&pageSize=20`, ensuring exactly one match.
- **Expected:** One item, `totalCount: 1`, `totalPages: 1`.
- **Actual:** One item and `totalCount: 1`, but `totalPages: 0`.

### S05 - Low-stock report misses products exactly at the threshold
- **Severity:** Medium
- **Steps:** Create an active product with `reorderLevel: 0` and no stock. GET `/api/reports/low-stock?search=<its-SKU>`.
- **Expected:** Available quantity 0 equals the threshold; the product appears.
- **Actual:** The product is omitted. The inventory summary can still count it as low stock.

### S06 - Discounted orders are overtaxed
- **Severity:** High
- **Steps:** Create a product priced at 100. Create a one-unit draft with `discountPercent: 10` and `taxPercent: 10`.
- **Expected:** Subtotal 100, discount 10, tax 9, total 99.
- **Actual:** Subtotal 100, discount 10, tax 10, total 100.

### S07 - Build fails during transaction setup validation
- **Severity:** Blocker
- **Steps:** Build the solution in Visual Studio, or run `dotnet build .\BugProject.csproj`.
- **Expected:** The application compiles and can launch.
- **Actual:** Compilation fails with CS1501, reporting that no `BeginTransactionAsync` overload takes two arguments. The API cannot be launched from this source.

### S08 - Build fails during category-list integration validation
- **Severity:** Blocker
- **Steps:** Build the same project and inspect all compilation diagnostics, not just the first error.
- **Expected:** Category listing compiles with the application.
- **Actual:** Compilation fails with CS1061, reporting that the category service contract does not contain `GetAllAsync`.

## Medium findings

### M01 - Product search cannot find an existing SKU
- **Severity:** Medium
- **Steps:** Create a product named `Mechanical Keyboard` with SKU `KEYBOARD-001`. GET `/api/products?search=KEYBOARD-001`. Also try `search=Mechanical`.
- **Expected:** A match in either SKU or name returns the product.
- **Actual:** Both searches omit the product when the text appears in only one of those fields.

### M02 - Inactive-product filter includes active products
- **Severity:** Medium
- **Steps:** In a fresh category create one active and one inactive product. GET `/api/products?categoryId=<category>&isActive=false`.
- **Expected:** Only the inactive product is returned.
- **Actual:** Both active and inactive products are returned. `isActive=true` behaves differently.

### M03 - A product's stock history contains other products' movements
- **Severity:** High
- **Steps:** Receive stock for products A and B, using distinguishable reasons. GET `/api/inventory/<A>/movements`.
- **Expected:** Every movement has `productId` equal to A.
- **Actual:** B's receipt appears in A's history; unrelated movement totals are included as well.

### M04 - Combining customer and status filters leaks unrelated orders
- **Severity:** High
- **Steps:** Create customer A and customer B, each with a draft order. GET `/api/orders?customerId=<A>&status=Draft`.
- **Expected:** Only A's draft orders are returned.
- **Actual:** B's draft orders are also returned. The customer filter works differently when status is omitted.

### M05 - Removing a draft line leaves it on the order
- **Severity:** High
- **Steps:** Create a draft with A quantity 1 and B quantity 1, each priced at 10. PUT the draft with only A quantity 1, discount/tax 0. Reload it.
- **Expected:** One line for A; subtotal and line sum both 10.
- **Actual:** Both A and B remain. Subtotal is 10 while the returned lines sum to 20.

### M06 - Draft quantity update changes totals but not quantity
- **Severity:** High
- **Steps:** Create a draft with one product priced at 10 and quantity 1. PUT the same draft with quantity 3 and discount/tax 0. Reload.
- **Expected:** Quantity 3, unit price 10, line total/subtotal 30.
- **Actual:** Quantity stays 1, while line total and subtotal become 30.

### M07 - Inventory valuation falls when stock is merely reserved
- **Severity:** High
- **Steps:** Receive 10 units of a product priced at 10. Record `/api/reports/inventory`. Confirm an order for 3 units but do not ship it. Read the report again; make no other stock changes.
- **Expected:** Physical stock and inventory value are unchanged; only reserved units increase by 3.
- **Actual:** Physical stock is unchanged but inventory value decreases by 30.

### M08 - Stale customer update silently overwrites newer changes
- **Severity:** High
- **Steps:** Read a customer's version V1. PUT a changed customer name using V1 and retain the returned V2. Submit another changed name using the old V1. Reload.
- **Expected:** The second PUT returns 409; the first change is preserved.
- **Actual:** The second PUT returns 200 and overwrites the first change despite using V1.

## Complex findings

### C01 - Rejected multi-product confirmation persists partial reservations
- **Severity:** Critical
- **Steps:** Create two products. Of the two returned GUIDs, use the one that sorts first as A and receive 10 units for it; leave B empty. Create a draft for A quantity 2 and B quantity 1. Confirm, then reload A, the order and movement history. If the empty product was processed first, repeat with a fresh pair and stock the other one.
- **Expected:** Confirmation returns 409; neither product changes, no reservation movement persists, and the order remains Draft.
- **Actual:** Confirmation returns 409 and the order remains Draft, but A has 2 reserved units and a persisted reservation movement. Retrying can accumulate more reservations.

### C02 - Cancelling a multi-line order leaves stock reserved
- **Severity:** Critical
- **Steps:** Receive 10 units each for A and B. Create and confirm an order for A quantity 2 and B quantity 3. Cancel using its current version. Reload both products.
- **Expected:** Order is Cancelled; both reservations are zero and physical stock remains 10 each.
- **Actual:** Order is Cancelled, but only one product is released. The other retains its reservation; observed example: A reserved 0, B reserved 3.

### C03 - Shipment leaves an extra physical unit and inconsistent movement balances
- **Severity:** Critical
- **Steps:** Receive 10 units of a fresh product. Create, confirm and ship an order for 3. Reload the product and inspect the shipment movement.
- **Expected:** On hand 7, reserved 0, available 7; the shipment movement reconciles a delta of -3 from 10 to 7.
- **Actual:** On hand 8, reserved 0, available 8. The shipment movement reports a -3 delta but a resulting physical balance of 8.

### C04 - Confirmation changes agreed prices without updating order totals
- **Severity:** Critical
- **Steps:** Receive stock for a product priced at 10. Create a draft for 2 units, discount/tax 0. Change the catalog price to 20 without editing the draft. Confirm and reload the order.
- **Expected:** The agreed draft snapshot remains unit price 10, line total/subtotal/total 20.
- **Actual:** Unit price becomes 20 and line total becomes 40, but subtotal and total stay 20.

### C05 - Item-only draft changes do not advance the order version
- **Severity:** High
- **Steps:** Create a one-line draft and retain its version. Rename the product without changing its price. PUT the same draft with identical customer, quantity, rates and other scalar fields. Reload.
- **Expected:** The explicit draft edit refreshes the product-name snapshot and produces a new order version, invalidating the previous version.
- **Actual:** The line's name changes but the order version is unchanged. Clients cannot detect this aggregate change using the token.

### C06 - Historical sales revenue changes after catalog edits
- **Severity:** Critical
- **Steps:** Receive 10 units of a fresh product priced at 10. Create, confirm and ship an order for 3 units, discount/tax 0. Record `/api/reports/sales` for a fixed interval surrounding its `shippedAt`. Reload the product for its latest version and change its catalog price to 20. Query the exact same interval again with no new shipments.
- **Expected:** Historical revenue, shipped-order count and order snapshots are unchanged; that order contributes 30.
- **Actual:** Revenue rises by 30, so that order now contributes 60. Shipped-order count and reported subtotal remain unchanged.

### C07 - Cancelling a draft consumes another order's reservations
- **Severity:** Critical
- **Steps:** Receive 10 units of one product. Create and confirm order A for 3. Create a separate draft B for 2 units of the same product, but do not confirm B. Cancel B and reload the product and A.
- **Expected:** B becomes Cancelled with no stock change; A remains Confirmed with all 3 units reserved.
- **Actual:** B becomes Cancelled and reserved stock falls from 3 to 1 while A remains Confirmed. Later shipping A can fail because its reservation is now insufficient.

### C08 - Shipping overwrites the confirmed fulfillment destination
- **Severity:** High
- **Steps:** Receive 10 units of a fresh product. Create a one-unit order with a custom `shippingAddress: "Order-specific destination"`. Confirm it. Change the customer's name to `"Renamed customer"` and address to `"New customer address"` without editing the order. Ship and reload it.
- **Expected:** The order retains its confirmed customer-name snapshot and the order-specific destination.
- **Actual:** Shipping replaces both with the customer's latest name and address, losing the selected destination.

## Verification status

All 22 runtime findings above were individually reproduced using fresh fixtures against a uniquely named temporary SQL Server database. That database was deleted afterwards. The final build was then checked for S07 and S08; the expected build failures are intentionally left unresolved. No answer-key tests, source locations or suggested repairs are included in the delivered project.
