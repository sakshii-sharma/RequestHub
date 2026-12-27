# RequestHub Use Cases

| ID    | Use case                      | Actor                 | Status                                  |
|-------|-------------------------------|-----------------------|-----------------------------------------|
| UC-01 | Log in                        | Any user              | Implemented, unit tested                |
| UC-02 | Access a protected resource   | Logged-in user        | Implemented, token creation unit tested |
| UC-03 | Refresh the access token      | Logged-in user        | Implemented, unit tested                |
| UC-04 | Log out                       | Logged-in user        | Implemented, unit tested                |
| UC-05 | Manage categories             | Logged-in user, Admin | Implemented, manually tested            |

## UC-01 Log in

### Main flow

1. The user sends email and password.
2. The system checks them and returns the user's details, a JWT access token (valid 15 minutes) and a refresh token (valid 7 days) with 200.

### Alternate flows

- Unknown email, wrong password or disabled account: 401 with a generic message.
- Five wrong passwords: account locked for 15 minutes, 429 with Retry-After.
- A successful login resets the failure count.

## UC-02 Access a protected resource

### Main flow

1. The user logs in (UC-01) and receives an access token.
2. The client calls a protected endpoint with the header `Authorization: Bearer <token>`.
3. The system validates the token's signature, issuer, audience and expiry.
4. The system builds the current user from the token's claims and runs the request.

### Alternate flows

- Token missing, expired, tampered with or signed with another key: 401 in the standard response envelope.
- Valid token but the user's role is not allowed: 403 in the standard response envelope.

## UC-03 Refresh the access token

### Main flow

1. The access token has expired and the client sends its refresh token.
2. The system finds the token by its hash and checks that it is active, not expired and that the user is still active.
3. The system issues a new access token and a new refresh token, and retires the old refresh token (rotation).
4. The system returns the new tokens with 200.

### Alternate flows

- Unknown, expired or revoked token, or disabled user: 401.
- A retired token is presented again: the system treats it as possible theft, revokes all of the user's active refresh tokens and returns 401. The user must log in again.

## UC-04 Log out

### Main flow

1. The client sends its refresh token to the logout endpoint.
2. The system revokes that refresh token and returns 200.

### Alternate flows

- Unknown or already revoked token: 200, nothing changes.
- The current access token stays valid until it expires (at most 15 minutes).

## UC-05 Manage categories

### Main flow

1. A logged-in user lists or views categories.
2. An Admin creates, updates or deletes a category.

### Alternate flows

- No token: 401.
- A logged-in user without the Admin role tries to create, update or delete: 403.
