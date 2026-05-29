# How to Add Skip Checks to All Test Methods

To update all test files with API availability checks, add this line at the beginning of each test method:

```csharp
Skip.If(!_fixture.IsApiAvailable, "API is not running. Start the API first: cd DavesShopAPI && dotnet run");
```

## Files to Update

1. ✅ ProductSearchTests.cs (DONE)
2. UnauthenticatedAccessTests.cs
3. AuthenticationTests.cs
4. ShoppingCartTests.cs
5. AdminProductTests.cs

## Example

### Before:
```csharp
[Fact]
public async Task MyTest_Should_DoSomething()
{
    // Arrange
    var something = "value";
    
    // Act
    // ...
}
```

### After:
```csharp
[Fact]
public async Task MyTest_Should_DoSomething()
{
    // Skip if API is not available
    Skip.If(!_fixture.IsApiAvailable, "API is not running. Start the API first: cd DavesShopAPI && dotnet run");
    
    // Arrange
    var something = "value";
    
    // Act
    // ...
}
```

## Bulk Update Script (PowerShell)

Run this from the project root to add checks to all remaining test files:

```powershell
# This is a manual process - update each test method one by one
# The Skip.If line should be added right after the method declaration
```
