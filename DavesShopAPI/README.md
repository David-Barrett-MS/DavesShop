# Dave's Shop API - Authentication Guide

## JWT Authentication

This API uses JWT (JSON Web Token) authentication. All role management endpoints require authentication.

### How to Use

1. **Register a new user**
   ```
   POST /api/auth/register
   Body: {
     "username": "testuser",
     "email": "test@example.com",
     "password": "password123"
   }
   ```
   - Returns a JWT token and user info with roles
   - New users are automatically assigned the "User" role

2. **Login**
   ```
   POST /api/auth/login
   Body: {
     "username": "testuser",
     "password": "password123"
   }
   ```
   - Returns a JWT token and user info with roles

3. **Using the Token**
   - Copy the token from the login/register response
   - In Swagger UI: Click the "Authorize" button (if configured) or add to headers manually
   - Add to request headers:
     ```
     Authorization: Bearer <your-token-here>
     ```

### Role-Protected Endpoints

The following endpoints require the **Admin** role:
- `POST /api/role/assign` - Assign a role to a user
- `POST /api/role/remove` - Remove a role from a user

The following endpoints require authentication but no specific role:
- `GET /api/role/user/{userId}` - Get roles for a user

### Response Codes
- **200 OK** - Request successful
- **401 Unauthorized** - No token provided or invalid token
- **403 Forbidden** - Valid token but user doesn't have required role (Admin)
- **404 Not Found** - Resource not found

### Testing with Swagger

1. Register or login to get a JWT token
2. Copy the token from the response
3. For protected endpoints, add the token to the Authorization header:
   - Header name: `Authorization`
   - Header value: `Bearer <paste-token-here>`

### Default Roles
- **Admin** - Full access to all endpoints including role management
- **User** - Standard user access (default for new registrations)

### Making a User an Admin

Since only Admins can assign roles, you'll need to manually add the Admin role to a user in the database initially, or update the registration logic temporarily to assign Admin role.

**SQL to make a user an Admin:**
```sql
-- Find the user ID
SELECT * FROM Users WHERE Username = 'youruser';

-- Find the Admin role ID (should be 1)
SELECT * FROM Roles WHERE Name = 'Admin';

-- Assign Admin role to user (replace X with actual UserId)
INSERT INTO UserRoles (UserId, RoleId, AssignedAt)
VALUES (X, 1, GETUTCDATE());
```
