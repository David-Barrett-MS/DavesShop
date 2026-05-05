# Bug Fixes

## Version 1.3 - Cart Line Items and Currency Display

### Issue 4: Cart Summary Showing $0 for Line Items

**Problem:**
Cart summary displayed all line items with $0 prices:
```
Items in cart: 5
  - Microphone USB 8 x 4 @ $0 = $0
  - Cleaning Kit 50 x 1 @ $0 = $0
  - Gaming Chair 10 x 3 @ $0 = $0
```

**Root Cause:**
Field name mismatch between API and test models:
- **API's `OrderItemResponse`** uses: `UnitPrice` and `Subtotal`
- **Test's `OrderItemResponse`** expected: `PriceAtPurchase` (which didn't exist)

When deserializing the JSON, `PriceAtPurchase` defaulted to 0 because the field didn't exist in the API response.

**Solution:**
1. Updated test's `OrderItemResponse` model to match the API:
   ```csharp
   // Before
   public decimal PriceAtPurchase { get; set; }

   // After
   public decimal UnitPrice { get; set; }
   public decimal Subtotal { get; set; }
   ```

2. Updated cart display to use correct fields and calculated subtotal:
   ```csharp
   // Before
   logger.Log($"  - {item.ProductName} x {item.Quantity} @ ${item.PriceAtPurchase} = ${item.Quantity * item.PriceAtPurchase}");

   // After
   logger.Log($"  - {item.ProductName} x {item.Quantity} @ £{item.UnitPrice} = £{item.Subtotal}");
   ```

**Files Changed:**
- `DavesShopAPI.Tests/Models/OrderResponse.cs` - Updated `OrderItemResponse` class
- `DavesShopAPI.Tests/Program.cs` - Updated cart summary display

---

### Issue 5: Currency Display ($ to £)

**Problem:**
All monetary values displayed with $ (US dollar) symbol instead of £ (British pound).

**Solution:**
Updated all currency displays throughout the test application:
- Product prices: `$29.99` → `£29.99`
- Cart totals: `Cart Total: $59.98` → `Cart Total: £59.98`
- Line items: `@ $15.00 = $60.00` → `@ £15.00 = £60.00`
- Checkout: `Total Amount: $245.67` → `Total Amount: £245.67`

**Files Changed:**
- `DavesShopAPI.Tests/Program.cs` - All currency display strings

---

### Example Output (After Fixes)

```
[INFO] Cart Summary
[INFO] --------------------------------------------------------------------------------
[INFO] Cart ID: 3
[INFO] Status: Cart
[INFO] Total Amount: £3834.44
[INFO] Items in cart: 5
[INFO]   - Microphone USB 8 x 4 @ £28.99 = £115.96
[INFO]   - Cleaning Kit 50 x 1 @ £12.50 = £12.50
[INFO]   - Gaming Chair 10 x 3 @ £249.99 = £749.97
[INFO]   - Laptop Stand 5 x 4 @ £35.00 = £140.00
[INFO]   - Card Reader 20 x 4 @ £18.75 = £75.00

[SUCCESS] ✓ Checkout completed successfully!
[INFO] Order ID: 123
[INFO] Status: Confirmed
[INFO] Total Amount: £1093.43
```

**Benefits:**
- ✅ Line items now show correct prices and subtotals
- ✅ Consistent currency symbol (£) throughout the application
- ✅ Accurate total calculations displayed
- ✅ Better readability for UK/European users

---

## Version 1.2 - Checkout SQL Parameter Fix

### Issue 3: Checkout Failing with SQL Conversion Error

**Problem:**
```
Checkout failed: Status: InternalServerError, 
Error: {"message":"Conversion failed when converting the nvarchar value 
'81,53,79,48,65' to data type int."}
```

**Root Cause:**
In `OrderService.CheckoutAsync()`, the SQL query for locking product rows was incorrectly parameterized:

```csharp
// WRONG - Passes comma-separated string as single parameter
var products = await _context.Products
    .FromSqlRaw(@"SELECT * FROM Products WITH (UPDLOCK, ROWLOCK) 
                  WHERE Id IN ({0})", 
                string.Join(",", productIds))
```

This created a query like:
```sql
WHERE Id IN ('81,53,79,48,65')  -- Single string parameter!
```

SQL Server tried to convert the entire comma-separated string `'81,53,79,48,65'` to an integer, causing the error.

**Solution:**
Properly parameterize the SQL query by creating individual parameters for each product ID:

```csharp
// CORRECT - Each ID becomes a separate parameter
var parameters = new List<object>();
var parameterNames = new List<string>();

for (int i = 0; i < productIds.Count; i++)
{
    parameterNames.Add($"{{p{i}}}");
    parameters.Add(productIds[i]);
}

var sql = $@"SELECT * FROM Products WITH (UPDLOCK, ROWLOCK) 
             WHERE Id IN ({string.Join(",", parameterNames)})";

var productList = await _context.Products
    .FromSqlRaw(sql, parameters.ToArray())
    .ToListAsync();
```

This generates proper SQL:
```sql
WHERE Id IN (@p0, @p1, @p2, @p3, @p4)  -- Separate parameters!
```

**Benefits:**
- ✅ Checkout now works correctly
- ✅ Maintains row-level locking for concurrency control
- ✅ Prevents SQL injection (proper parameterization)
- ✅ Handles any number of cart items

**Files Changed:**
- `DavesShopAPI/Services/OrderService.cs` - Fixed `CheckoutAsync` method

---

## Version 1.1 - JSON and Reporting Fixes

### Issue 1: JSON Deserialization Error (Cart Tests)

**Problem:**
```
The JSON value could not be converted to System.String. 
Path: $.status | LineNumber: 0 | BytePositionInLine: 29.
```

**Root Cause:**
The API returns the `OrderStatus` as an **enum integer** (0=Cart, 1=Pending, etc.), but the test's `OrderResponse` model expected a `string`.

**Solution:**
Updated `OrderResponse.cs` to:
- Change `Status` property from `string` to `int`
- Added `StatusText` property that converts the integer to a human-readable string
- Implemented `GetStatusText()` helper method with enum mapping:
  - 0 → "Cart"
  - 1 → "Pending"
  - 2 → "Confirmed"
  - 3 → "Processing"
  - 4 → "Shipped"
  - 5 → "Delivered"
  - 6 → "Cancelled"

**Files Changed:**
- `DavesShopAPI.Tests/Models/OrderResponse.cs`
- `DavesShopAPI.Tests/Program.cs` (updated to use `StatusText` instead of `Status`)

---

### 2. Incorrect Test Result Reporting

**Problem:**
The test suite always reported "All Tests Completed Successfully!" even when tests failed.

**Root Cause:**
The test execution flow had no mechanism to track individual test results (pass/fail/warning).

**Solution:**
Implemented comprehensive test result tracking:

1. **Created `TestResults` class** in `Program.cs`:
   - Tracks `TotalTests`, `PassedTests`, `FailedTests`, and `Warnings`
   - Methods: `RecordPass()`, `RecordFail()`, `RecordWarning()`

2. **Updated all test methods** to accept and use `TestResults`:
   - `TestUnauthenticatedAccess()`
   - `AdminLoginAndProductUpload()`
   - `RegisterNewUser()`
   - `UserShoppingFlow()`

3. **Added result tracking** after each test operation:
   - Success → `results.RecordPass()`
   - Failure → `results.RecordFail()`
   - Unexpected behavior → `results.RecordWarning()` + `results.RecordFail()`

4. **Enhanced final reporting** with detailed summary:
   ```
   Test Execution Summary
   Total Tests: 65
   Passed: 63
   Failed: 2
   Warnings: 2
   
   [ERROR] Some tests failed. Review the log for details.
   ```

**Files Changed:**
- `DavesShopAPI.Tests/Program.cs` - All test methods updated

---

## Test Results Now Tracked

### Step 1: Unauthenticated Access (6 tests)
- GET /api/product ✓
- GET /api/product/categories ✓
- POST /api/product (should fail) ✓
- GET /api/order/cart (should fail) ✓
- POST /api/order/cart/items (should fail) ✓
- POST /api/order/checkout (should fail) ✓

### Step 2: Admin Operations (52+ tests)
- Admin login ✓
- Get categories ✓
- Create 50 products (tracked individually)
- Admin logout ✓

### Step 3: User Registration (1 test)
- Register new user ✓

### Step 4: Shopping Flow (8 tests)
- User login ✓
- List products ✓
- Add to cart (×5, tracked individually)
- Get cart summary ✓
- Checkout ✓
- User logout ✓

**Total: ~67 individual tests tracked**

---

## Output Examples

### All Tests Pass
```
================================================================================
  Test Execution Summary
================================================================================
[2024-04-24 14:30:50] [INFO] Total Tests: 67
[2024-04-24 14:30:50] [INFO] Passed: 67
[2024-04-24 14:30:50] [INFO] Failed: 0
[2024-04-24 14:30:50] [INFO] Warnings: 0

[2024-04-24 14:30:50] [SUCCESS] ✓ All Tests Completed Successfully!
```

### Some Tests Fail
```
================================================================================
  Test Execution Summary
================================================================================
[2024-04-24 14:30:50] [INFO] Total Tests: 67
[2024-04-24 14:30:50] [INFO] Passed: 65
[2024-04-24 14:30:50] [INFO] Failed: 2
[2024-04-24 14:30:50] [INFO] Warnings: 0

[2024-04-24 14:30:50] [ERROR] ✗ Some tests failed. Review the log for details.
```

### Tests Pass with Warnings
```
================================================================================
  Test Execution Summary
================================================================================
[2024-04-24 14:30:50] [INFO] Total Tests: 67
[2024-04-24 14:30:50] [INFO] Passed: 67
[2024-04-24 14:30:50] [INFO] Failed: 0
[2024-04-24 14:30:50] [INFO] Warnings: 2

[2024-04-24 14:30:50] [WARNING] ⚠ All tests passed but there were warnings.
```

---

## Backward Compatibility

All existing functionality remains unchanged:
- Same test flow (Steps 1-4)
- Same logging output format
- Same log file creation
- Same user prompts

Only additions:
- Accurate test result tracking
- Summary statistics at the end
- Status fields display human-readable text

---

## Testing the Fixes

To verify the fixes work:

1. **Test JSON Deserialization Fix:**
   - Run the test suite
   - Cart operations (add to cart, get cart, checkout) should complete without JSON errors
   - Status fields should display as "Cart", "Pending", etc. instead of numbers

2. **Test Result Tracking:**
   - Introduce a deliberate failure (e.g., wrong API URL)
   - Verify the final summary shows failed test count
   - Verify "Some tests failed" message appears

3. **Verify No Regressions:**
   - Run full test suite against working API
   - All tests should pass
   - Final message should be "All Tests Completed Successfully!"

---

## Version History

- **v1.0** - Initial release
- **v1.1** - Fixed JSON deserialization bug and test result tracking
- **v1.2** - Fixed SQL parameter conversion error in checkout process
- **v1.3** - Fixed cart line item display (field name mismatch) and changed currency to £
