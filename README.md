# Open Game Backend

[![Tests](https://github.com/G0d1y/game-backend-api/actions/workflows/tests.yml/badge.svg)](https://github.com/G0d1y/game-backend-api/actions/workflows/tests.yml)

A small backend for online games: accounts, a coin wallet, a shop and a leaderboard.
Built with ASP.NET Core 10, EF Core and SQL Server, for game developers who do not want to write these parts again.

![The try-it page: ten phones buy at once, one purchase passes](docs/try-it.png)

## What it does

| Part | How it works |
|---|---|
| Login | Username and password, or a code by SMS. Each can be turned off. One account can use both. |
| Tokens | A 15 minute access token (JWT) and a 30 day refresh token that works once. |
| Wallet | Every coin change is a line in a ledger, so a balance can always be explained. |
| Shop | The price comes from the database, never from the game. |
| Match results | Only your game server can give coins and points, with a secret key. |
| Leaderboard | Top 50, equal scores share a rank. |

## The hard part: paying once

A player with 100 coins presses "buy" on two phones at the same moment.
If the server first reads the balance and then lowers it, both purchases can pass.

Here the check and the change are one SQL statement, in one transaction with the item and the ledger line.
Every purchase and match result also carries a `requestId`: if the connection drops and the game sends it again, it is not paid again.

`WalletAndShopTests` proves both with 10 purchases at the same time.

## Run it

**With Docker:** copy `.env.example` to `.env`, fill it in, then:

```
docker compose up --build
```

**On Windows with the .NET 10 SDK and SQL Server LocalDB:**

```
dotnet run --project src/GameBackend.Api
```

The API is on `http://localhost:5031`. In development SMS codes are printed in the console.
Open that address for a page where ten phones buy the same item at the same moment. It is only there when `DemoPage` is on.
Example requests are in [GameBackend.Api.http](src/GameBackend.Api/GameBackend.Api.http).

**Tests** (need LocalDB, each test class makes and deletes its own database):

```
dotnet test
```

## Endpoints

| Method | Path | Who |
|---|---|---|
| POST | `/api/auth/register`, `/api/auth/login`, `/api/auth/refresh` | anyone |
| POST | `/api/auth/phone/code`, `/api/auth/phone/login` | anyone |
| GET | `/api/me`, `/api/me/coins`, `/api/me/items`, `/api/me/rank` | player |
| POST | `/api/me/phone` | player |
| GET | `/api/shop`, `/api/leaderboard` | anyone |
| POST | `/api/shop/{itemId}/buy` | player |
| POST | `/api/server/results` | game server (`X-Server-Key`) |
| POST | `/api/dice/roll` | anyone |

## Settings

| Setting | Meaning |
|---|---|
| `ConnectionStrings:GameDb` | SQL Server connection |
| `Jwt:Key` | Secret that signs tokens, at least 32 characters |
| `Server:Key` | Secret of your game server. Empty means its endpoints are closed |
| `Login:Password`, `Login:Sms` | Turn login methods on or off |
| `Coins:SignupGift` | Coins for a new player |
| `DemoPage` | The try-it page. Leave it off on a real server |
| `Limits:login`, `Limits:register` | Tries per minute for one address, 10 each |
| `Database:MigrateOnStart` | Update the database when the server starts |

To use SMS in production, write a class for your provider that implements `ISmsSender` and register it in `Program.cs`.

## Known limits

- The login limit counts per IP address in the memory of one server. Behind a reverse proxy, set up forwarded headers first, or all players share one limit.
- Expired refresh tokens of a player are removed at their next login, not before.
- Shop items are added with a migration, there is no admin panel.

Why things are built this way: [docs/decisions.md](docs/decisions.md) (Persian).

Built with the help of AI (Claude Code).

Licence: [MIT](LICENSE).
