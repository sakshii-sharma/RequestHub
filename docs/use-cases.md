# RequestHub Use Cases

| ID    | Use case | Actor    | Status                   |
|----   |----------|-------   |--------                  |
| UC-01 | Log in   | Any user | Implemented, unit tested |

## UC-01 Log in

### Main flow

1. The user sends email and password.
2. The system checks them and returns the user's details with 200.

### Alternate flows

- Unknown email, wrong password or disabled account: 401 with a generic message.
- Five wrong passwords: account locked for 15 minutes, 429 with Retry-After.
- A successful login resets the failure count.
