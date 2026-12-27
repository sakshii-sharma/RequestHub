# RequestHub Use Cases

| ID    | Use case                      | Actor           | Status                                  |
|-------|-------------------------------|-----------------|-----------------------------------------|
| UC-01 | Log in                        | Any user        | Implemented, unit tested                |
| UC-02 | Access a protected resource   | Logged-in user  | Implemented, token creation unit tested |

## UC-01 Log in

### Main flow

1. The user sends email and password.
2. The system checks them and returns the user's details and a JWT access token (valid 15 minutes) with 200.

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
- Valid token but the user's role is not allowed: 403 in the standard response envelope (role checks come with the Categories API).
