# Quick Start Guide

## Running the Tests in 3 Easy Steps

### Step 1: Start Your API
Make sure Dave's Shop API is running. Note the URL (e.g., `https://localhost:7123`)

### Step 2: Run the Test Application
Open a terminal in the `DavesShopAPI.Tests` folder and run:
```bash
dotnet run
```

### Step 3: Follow the Prompts
1. Enter the API base URL
2. Enter admin credentials when prompted
3. Watch the tests run automatically!
4. Enter admin credentials again for cleanup step

## What Gets Tested?

✓ **Unauthenticated Access** - Verifies security is working  
✓ **Admin Operations** - Creates 50 sample products  
✓ **User Registration** - Creates a new test user  
✓ **Shopping Flow** - Adds items to cart and completes checkout  
✓ **Cleanup** - Updates test products with "TEST-" prefix and marks them as deleted, removes test user

## Output

All test results are displayed in the console and saved to a timestamped log file (e.g., `test_log_20240423_143015.txt`)

## Sample Output

```
[2024-04-23 14:30:15] [SUCCESS] ✓ Successfully retrieved products without authentication (Count: 0)
[2024-04-23 14:30:16] [SUCCESS] ✓ Successfully retrieved categories without authentication (Count: 5)
[2024-04-23 14:30:17] [SUCCESS] ✓ Product creation correctly blocked without authentication
[2024-04-23 14:30:18] [SUCCESS] ✓ Admin logged in successfully
[2024-04-23 14:30:19] [INFO]   [1/50] Created: Wireless Mouse 1 (ID: 123, Stock: 145, Price: £29.99)
...
[2024-04-23 14:30:45] [SUCCESS] ✓ User registered successfully
[2024-04-23 14:30:46] [SUCCESS] ✓ Added Product ID 125 (Qty: 3) to cart. Cart Total: £89.97
...
[2024-04-23 14:30:50] [SUCCESS] ✓ Checkout completed successfully!
```

## Need Help?

See the full README.md for detailed documentation, troubleshooting tips, and customization options.
