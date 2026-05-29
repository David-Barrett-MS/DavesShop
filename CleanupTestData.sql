-- ============================================================================
-- Dave's Shop API - Test Data Cleanup Script
-- ============================================================================
-- This script removes test data created by the DavesShopAPI.Tests console app
-- Run this script manually after running tests to clean up the database
-- 
-- IMPORTANT: Review the data that will be deleted before executing!
-- ============================================================================

USE [DavesShopDB]  -- Replace with your actual database name if different
GO

-- Begin Transaction for safety
BEGIN TRANSACTION
GO

-- Display counts before cleanup
PRINT '============================================================================'
PRINT 'TEST DATA CLEANUP - BEFORE COUNTS'
PRINT '============================================================================'

DECLARE @ProductCount INT
DECLARE @UserCount INT
DECLARE @CategoryCount INT
DECLARE @OrderCount INT

SELECT @ProductCount = COUNT(*) FROM Products WHERE Name LIKE 'TEST-%' OR Name LIKE '%Test Product%'
SELECT @UserCount = COUNT(*) FROM Users WHERE Username LIKE 'testuser%' OR Email LIKE 'testuser%'
SELECT @CategoryCount = COUNT(*) FROM Categories WHERE Name LIKE 'TEST-%' OR Name LIKE '%Test Category%'
SELECT @OrderCount = COUNT(DISTINCT o.Id) FROM Orders o 
    INNER JOIN Users u ON o.UserId = u.Id 
    WHERE u.Username LIKE 'testuser%'

PRINT 'Products with test names: ' + CAST(@ProductCount AS VARCHAR)
PRINT 'Test users: ' + CAST(@UserCount AS VARCHAR)
PRINT 'Test categories: ' + CAST(@CategoryCount AS VARCHAR)
PRINT 'Orders from test users: ' + CAST(@OrderCount AS VARCHAR)
PRINT ''

-- ============================================================================
-- STEP 1: Delete Order Items for Test Users
-- ============================================================================
PRINT '============================================================================'
PRINT 'STEP 1: Deleting Order Items for Test Users...'
PRINT '============================================================================'

DELETE FROM OrderItems
WHERE OrderId IN (
    SELECT o.Id FROM Orders o
    INNER JOIN Users u ON o.UserId = u.Id
    WHERE u.Username LIKE 'testuser%' OR u.Email LIKE 'testuser%'
)

PRINT 'Order items deleted: ' + CAST(@@ROWCOUNT AS VARCHAR)
PRINT ''

-- ============================================================================
-- STEP 2: Delete Orders for Test Users
-- ============================================================================
PRINT '============================================================================'
PRINT 'STEP 2: Deleting Orders for Test Users...'
PRINT '============================================================================'

DELETE FROM Orders
WHERE UserId IN (
    SELECT Id FROM Users
    WHERE Username LIKE 'testuser%' OR Email LIKE 'testuser%'
)

PRINT 'Orders deleted: ' + CAST(@@ROWCOUNT AS VARCHAR)
PRINT ''

-- ============================================================================
-- STEP 3: Delete User Roles for Test Users
-- ============================================================================
PRINT '============================================================================'
PRINT 'STEP 3: Deleting User Roles for Test Users...'
PRINT '============================================================================'

DELETE FROM UserRoles
WHERE UserId IN (
    SELECT Id FROM Users
    WHERE Username LIKE 'testuser%' OR Email LIKE 'testuser%'
)

PRINT 'User roles deleted: ' + CAST(@@ROWCOUNT AS VARCHAR)
PRINT ''

-- ============================================================================
-- STEP 4: Delete Test Users
-- ============================================================================
PRINT '============================================================================'
PRINT 'STEP 4: Deleting Test Users...'
PRINT '============================================================================'

DELETE FROM Users
WHERE Username LIKE 'testuser%' OR Email LIKE 'testuser%'

PRINT 'Users deleted: ' + CAST(@@ROWCOUNT AS VARCHAR)
PRINT ''

-- ============================================================================
-- STEP 5: Delete Test Products (HARD DELETE)
-- ============================================================================
PRINT '============================================================================'
PRINT 'STEP 5: Deleting Test Products...'
PRINT '============================================================================'

-- Permanently delete test products
-- This is only possible from this SQL script - the API only performs soft deletes
DELETE FROM Products
WHERE Name LIKE 'TEST-%' OR Name LIKE '%Test Product%'

PRINT 'Test products permanently deleted: ' + CAST(@@ROWCOUNT AS VARCHAR)
PRINT ''

-- ============================================================================
-- STEP 6: Delete Test Categories
-- ============================================================================
PRINT '============================================================================'
PRINT 'STEP 6: Deleting Test Categories...'
PRINT '============================================================================'

-- Note: This will fail if any products reference these categories
-- You may need to reassign products to a different category first
DELETE FROM Categories
WHERE (Name LIKE 'TEST-%' OR Name LIKE '%Test Category%')
  AND Id != 0  -- Don't delete the default "Uncategorized" category

PRINT 'Test categories deleted: ' + CAST(@@ROWCOUNT AS VARCHAR)
PRINT ''

-- ============================================================================
-- Display Final Counts
-- ============================================================================
PRINT '============================================================================'
PRINT 'TEST DATA CLEANUP - AFTER COUNTS'
PRINT '============================================================================'

SELECT @ProductCount = COUNT(*) FROM Products WHERE Name LIKE 'TEST-%' OR Name LIKE '%Test Product%'
SELECT @UserCount = COUNT(*) FROM Users WHERE Username LIKE 'testuser%' OR Email LIKE 'testuser%'
SELECT @CategoryCount = COUNT(*) FROM Categories WHERE Name LIKE 'TEST-%' OR Name LIKE '%Test Category%'
SELECT @OrderCount = COUNT(DISTINCT o.Id) FROM Orders o 
    INNER JOIN Users u ON o.UserId = u.Id 
    WHERE u.Username LIKE 'testuser%'

PRINT 'Remaining products with test names: ' + CAST(@ProductCount AS VARCHAR)
PRINT 'Remaining test users: ' + CAST(@UserCount AS VARCHAR)
PRINT 'Remaining test categories: ' + CAST(@CategoryCount AS VARCHAR)
PRINT 'Remaining orders from test users: ' + CAST(@OrderCount AS VARCHAR)
PRINT ''

-- ============================================================================
-- Commit or Rollback
-- ============================================================================
PRINT '============================================================================'
PRINT 'REVIEW THE RESULTS ABOVE'
PRINT '============================================================================'
PRINT 'If the cleanup looks correct, uncomment the COMMIT line below.'
PRINT 'Otherwise, the transaction will be rolled back.'
PRINT '============================================================================'

-- COMMIT TRANSACTION
-- GO

-- Rollback by default for safety
ROLLBACK TRANSACTION
GO

PRINT ''
PRINT '============================================================================'
PRINT 'TRANSACTION ROLLED BACK (Safety Default)'
PRINT '============================================================================'
PRINT 'To permanently delete the test data:'
PRINT '1. Review the counts and operations above'
PRINT '2. Uncomment the COMMIT TRANSACTION line'
PRINT '3. Comment out or remove the ROLLBACK TRANSACTION line'
PRINT '4. Run the script again'
PRINT '============================================================================'
