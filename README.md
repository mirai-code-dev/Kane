<p align="center">
  <img src="docs/banner.en.png" alt="Kane, a real-time auction. Made by Mirai Code." width="100%">
</p>

[Português](README.pt-BR.md) · [Live demo](https://kane.miraicode.dev)

Kane is a live auction: many participants bid on the same item at the same time, and the server decides who is ahead. All data is fictional and no real money is involved.

> **Status: work in progress.** The skeleton, the data model and the use-case pipeline are done and tested. The use cases (session, auction, bid), the API and the real-time layer do not exist yet. The [Roadmap](#roadmap) lists what is missing.

## The name

In Japanese, 金 (money) and 鐘 (bell) are written differently and read the same: *kane*. An auction is exactly that, money and a bell that marks the end. *Kyōbai* (競売) is the word for auction.

## Problem and solution

**Problem.** When two bids arrive in the same millisecond, someone has to win, and the loser's balance can be neither stuck nor negative. It is easy to state and easy to get wrong: races between requests, credit holds, requests repeated by the network, an auction ending on the client's clock.

**Solution.** A .NET backend where the database is the source of truth for concurrency (unique index and `RowVersion`), every bid is idempotent, the leading bid's credit is held and released when someone outbids it, and the server clock decides when an auction ends. A bot simulates participants so the demo never sits idle.

There is no results section: without a real measurement it does not exist. When there is a load test, the number goes here.

## Business rules

- **Anonymous session.** One click creates a participant with a generated name and a short-lived JWT. No email, no password, no personal data.
- **Fictional credits.** Each session starts with a fixed balance. The session expires after about 24 hours, and the Worker deletes it once nothing points to it any more (see Trade-offs).
- **Reserved balance.** While a participant leads, that amount is held. One balance can lead only one auction at a time, so it cannot win two concurrent auctions it could pay for only once.
- **Automatic bid.** A bid can carry a ceiling: the system covers rival bids on the bidder's behalf, only as much as needed, up to that ceiling. What is held is the ceiling; when the auction closes the winner pays the final price and the surplus returns to the balance. A rival bid that does not pass the ceiling is covered on the spot (the response says so).
- **Anti-sniping, per auction.** A bid in the last N seconds pushes the end by M seconds (30 and 30 by default; 0 and 0 turns it off). Extensions are capped (10 by default, up to 100): after the cap the bid still counts but the end no longer moves, so continuous bidding cannot keep an auction open forever. Only the auction's creator sets N, M and the cap.
- **Questions to the seller.** Any participant except the creator can ask a public question on an open auction, and only the creator answers, once. Someone with 3 unanswered questions waits, so one session cannot flood the seller. Questions and answers reach the screen live; the bots answer the questions on their own auctions through the same use case.
- **Roles.** A session carries a role (`participant`; the Worker and bot use `system`). Use cases require roles, not one permission per action.
- **Server clock.** The client only displays the countdown; the server closes the auction.

## Stack

.NET 10, ASP.NET, EF Core 10 (code first) and SQL Server. Mediator (source generated), FluentValidation and Mapperly. Tests with xUnit v3 and, for database tests, a real SQL Server in a container (Testcontainers). The front end lives in a separate repository.

## Architecture

Vertical slice with focused services. Layers only depend on the ones below:

```
Common  ->  Database  ->  Service  ->  Infrastructure  ->  Api | Worker
```

| Project | Role |
|---|---|
| `Kane.Common` | Dependency-free kernel: enums, constants (such as roles) and pure helpers. |
| `Kane.Database` | `DbContext`, entities, configurations and migrations. It describes how data is stored and decides no rules. |
| `Kane.Service` | Where the rules live. A folder under `Features/` is one use case, with `Command`, `Handler`, `Response`, `Validator` and `Mapper`. |
| `Kane.Infrastructure` | Implementations of the ports the core declares (SDKs and external services). |
| `Kane.Api` / `Kane.Worker` | The hosts: HTTP and SignalR, and the background process (bot, expired-session cleanup). |

### The use-case pipeline

Every Command and Query goes through the same behaviors, in this order (the first is the outermost):

| # | Behavior | What it guarantees |
|---|---|---|
| 1 | `NestedRequestGuard` | A handler never calls another handler. Shared logic becomes a service. |
| 2 | `Authorization` | No role, no work done. Every request declares `[RequireRole]` or `[AnonymousAccess]`; with neither, it is denied. |
| 3 | `Validation` | An invalid request never opens a transaction. Responds 400 with errors per field. |
| 4 | `InMemoryIdempotent` | First level, in process memory for about a minute. A duplicate that arrives while the first is running gets 409; one that arrives after gets the same response. No connection used. |
| 5 | `Transaction` | A Command opens a transaction, the handler runs, there is a single `SaveChanges`, then commit. A unique-index violation or a lost `RowVersion` race becomes 409. |
| 6 | `DatabaseIdempotent` | Second level, inside the transaction. The key and the response are saved in the same commit as the effect, so a rollback undoes the key too. It lasts about 8 days and survives restarts. |

The order is a mechanism, not a preference: swapping two lines switches off a guarantee. That is why each behavior has its own tests.

## Trade-offs

**SQL Server instead of PostgreSQL.** Gains: it is the database Mirai Code's shared standards use, and tests run against the real thing. Loses: Postgres is free on any host and more common in public demos. Migrating would make sense if public hosting cost becomes a concern.

**Source-generated Mediator instead of MediatR.** Gains: no runtime reflection, a missing handler is a compile error, and there is no commercial license to track. Loses: MediatR has a much larger ecosystem and more examples.

**Authorization in the pipeline, default-deny.** The attribute sits on the Command/Query and the behavior enforces it, so a use case is protected on any host (the API and the Worker's bot). Gains: forgetting the attribute fails loudly instead of opening the use case. Loses: every request, even public ones, needs a declaration. The alternative, an ASP.NET filter, is simpler but only protects HTTP.

**Roles instead of one permission per action.** A token carries a role (`participant`, `system`) and a use case lists the roles allowed (`[RequireRole(Roles.Participant)]`). Gains: the catalog stays small as use cases grow, and who can do what reads straight from the attributes. Loses: a role is coarse; "only the creator" is a rule about the data, so it lives in the handler. Per-action permissions would make sense once roles need fine exceptions.

**Reserved balance instead of checking the balance only at close.** Gains: a balance cannot lead several auctions it could pay for only once. Loses: more writes per bid (reserve the new leader, release the old one), all in the same transaction. Checking only at close is simpler, but lets one balance "win" twice.

**Hold the ceiling, not the current price, for automatic bids.** Gains: the system can raise the leader's bid with no new balance check, so it can never promise money the participant has already spent elsewhere. Loses: the balance looks lower than what is really owed until the auction closes (the surplus is released then). Holding only the current price would free more balance, but an automatic raise could fail for lack of funds halfway through a fight.

**Polling the auction list instead of pushing it.** The list refreshes every 4 seconds (paused while the tab is hidden), and the Open tab hides what already passed its end without waiting. Gains: no extra room in the hub and no new event for "an auction was created". Loses: up to 4 seconds before a new auction shows up, and a request per tab. A lobby group in SignalR would be instant, but needs events the system does not publish today.

**Outbox plus a dispatcher instead of publishing right after the commit.** A use case writes the event in the same transaction as the change, and a dispatcher in the Api reads the table and pushes it over SignalR. Gains: no lost or phantom events if the process dies between commit and publish, and events written by the Worker (auction closed) reach the browser with no link between the two processes. Loses: up to about 250 ms of delay from polling, and it assumes a single Api instance; with several, each reaches only its own clients and the path is a backplane (Redis or Azure SignalR) plus claiming messages in the database. Publishing in-process after the commit is simpler, but only works for events the Api itself caused.

**Bots are real participants that go through the same use cases.** The Worker keeps a few bots (named "Bot ...", so nobody mistakes them for people) that create auctions and bid, so a visitor who arrives alone finds a live auction house. A pure `BotStrategy` decides what to do; the Worker runs each move through the same `Create` and `Place` use cases as an `ActAs` participant. Gains: a bot can never break a rule a person obeys (own auction, balance, minimum bid), and the demo exercises the real path, including concurrency. Loses: the bot adds load and rows, which is why it has its own ledger purge and refill. A bot that writes straight to the tables would be simpler and cheaper, but would prove nothing.

**Cleanup follows the references, in order.** Closed auctions go after a day (their bids go with them); an expired session goes only when no bid, auction or leadership points to it; a bot never goes. The credit ledger keeps its rows when an auction is deleted (the link is set to null), so a balance is still explained by its ledger. Deleting an expired session in one step would need cascading deletes through other participants' ledgers, or breaking an auction's history.

**Ids generated in code (`Entity` base class), with `ValueGeneratedNever`.** Every entity gets a sequential Guid when it is instantiated, so a handler can use `bid.Id` in an event or a token before anything is saved. The model also tells EF Core that the database never generates the key. Without that, EF assumes any entity whose key is already filled and that is added through the navigation of a tracked parent is an existing row, and it issues an UPDATE instead of an INSERT; the symptom was a false 409. Gains: the Id is known at once, it is testable without a database, and the INSERT/UPDATE guess disappears. Loses: the class must inherit `Entity` (an architecture test enforces it), and keys derived from data, such as idempotency keys, stay outside. Letting EF generate the Id on `Add` (`SequentialGuidValueGenerator`) needs no base class, but the Id only exists after `Add`.

**Idempotency key derived from the data, not generated by the client.** For a bid the key is a hash of (participant, auction, amount), built at the API edge. Gains: a retry always produces the same key without the client having to remember anything, and the key never depends on a clock, since a retry happens at another time. A late retry (after the bidder was already outbid) returns the original response instead of a confusing 409. Loses: it cannot tell a deliberate repeat from a retry, which here is fine because two equal bids are never valid anyway. A key generated once by the client (an `Idempotency-Key` header) is the right choice when the same data can legitimately happen twice, such as paying the same amount to the same person.

**Why polling and not a push from the database or the Worker?** The alternatives are a notification from SQL Server (Service Broker or `SqlDependency`), the Worker calling the Api over HTTP right after it writes, or a message broker (RabbitMQ, Azure Service Bus). Each gives near-zero latency, but each adds a moving part: it ties the code to one database feature, couples the two processes, or adds infrastructure to run. Polling a small filtered index every 250 ms costs almost nothing, survives restarts of either process (the event is in the table), and 250 ms is invisible in an auction. It becomes worth revisiting with several Api instances, where a broker or a backplane is needed anyway.

**Anonymous session instead of sign-up.** Gains: no personal data, no privacy-law exposure, and the demo starts in one click. Loses: no history between visits. Optional sign-up remains a possible evolution.

**Optimistic concurrency instead of locks.** `RowVersion` on the auction and a unique index on `(AuctionId, Amount)`. Gains: no blocking and no deadlocks under many bids. Loses: whoever loses the race has to retry. In an auction, where only one bid can be the highest, that is the right behavior.

## Running it

Requires the .NET 10 SDK.

```bash
dotnet build Kane.slnx
dotnet test --solution Kane.slnx      # Microsoft.Testing.Platform runner, set in global.json
dotnet run --project src/Kane.Api     # GET /health returns 200; API docs (Scalar) at /docs in Development, or with Docs:Enabled=true
```

To run the use cases you need SQL Server. `compose.yaml` starts a local one (container runtime: Docker or Podman):

```bash
docker compose up -d        # or: podman compose up -d
dotnet ef database update --project src/Kane.Database
curl -X POST http://localhost:5000/api/sessions   # 201 with the anonymous session and its token
```

Fictional demo data comes from the bots in the Worker, which open auctions and bid. Integration tests start their own SQL Server through Testcontainers.

### The whole stack in containers

`compose.full.yaml` runs SQL Server, the migration (EF bundle, runs once), the API, the Worker with the bots and the front end behind nginx. Only the front end is published; the API and the database stay on the internal network. The two secrets have no default on purpose:

```bash
cp .env.example .env     # fill SQL_PASSWORD and JWT_SIGNING_KEY (openssl rand -base64 48)
docker compose -f compose.full.yaml up --build   # http://localhost:8080
```

The `kane-web` and `mirai-code-ui` repositories must sit next to this one (or be pointed to by `KANE_WEB_DIR` and `MIRAI_UI_DIR`); the private UI package is built from source, never published. Building the front image needs Docker with BuildKit (Podman's compose socket lacks named build contexts).

### Published images

Every push to `main` that passes the tests and the Trivy scan publishes three public images to the GitHub Container Registry, with no need to compile anything:

```bash
podman pull ghcr.io/mirai-code-dev/kane-api:latest      # also kane-worker and kane-migrate
```

Tags: `latest`, the short commit SHA, and `X.Y.Z` for a `vX.Y.Z` tag. The images carry no secrets: they need a SQL Server (`ConnectionStrings__Kane`) and, for the API, `Jwt__SigningKey`, exactly as `compose.full.yaml` passes them. Run `kane-migrate --connection "<connection string>"` once before the API.

What to check before exposing it:

- **Signing key.** `Jwt:SigningKey` is required outside Development and must have 32 bytes or more; whoever has it can mint sessions. It comes from the environment, never from a committed file.
- **Proxy and real IP.** The rate limit is per IP, so the API only trusts `X-Forwarded-For` from the networks listed in `ForwardedHeaders:KnownNetworks`. Without the list the header is ignored. The compose lists the Docker (`172.16.0.0/12`) and Podman (`10.0.0.0/8`) networks; if yours uses another range, every visitor looks like the tunnel and shares one limit.
- **Bounded input.** Prices, increments and bids are capped at `Creditos.ValorMaximo` (1 billion), so the auction arithmetic cannot overflow. In the hub, a connection joins only existing auctions and at most 10 rooms.
- **Token in the URL.** SignalR sends the token as `?access_token`. The nginx in `kane-web` logs only the path, and the error log is limited to critical failures. Any other proxy or CDN in front must do the same.
- **TLS.** The compose speaks plain HTTP; TLS belongs to the edge (Caddy, a load balancer, Cloudflare). Behind it, `X-Forwarded-Proto` already flows through.
- **CORS.** Off by default. With the front on another origin (Cloudflare Pages), list it in `Cors:AllowedOrigins` (compose: `CORS_ORIGIN`). No credentials are allowed, since the token travels in a header or in the query, and `Date` is exposed because the front uses it to correct the auction clock.
- **Docs.** Scalar stays off outside Development unless `Docs:Enabled=true`.
- **One Worker.** Closing auctions and the bots assume a single Worker instance.

### Public demo (front on Cloudflare Pages, API behind a tunnel)

The front is static and always up, so it can explain when the back end is off (see the `kane-web` README). The API, the Worker and SQL Server run on any machine with Docker, reached through a Cloudflare Tunnel: no open port, and TLS at Cloudflare.

1. In Cloudflare Zero Trust, create a tunnel, copy its token and add a public hostname (for example `kane-api.<your domain>`) pointing to `http://api:8080`.
2. In `.env`: `TUNNEL_TOKEN` and `CORS_ORIGIN` (the front's origin, for example `https://kane.<your domain>`).
3. `docker compose -f compose.full.yaml --profile tunnel up -d sqlserver migrate api worker tunnel` (without `web`: the front lives on Pages).
4. Build the front with `VITE_API_URL=https://kane-api.<your domain>`.

To turn the demo off, `docker compose -f compose.full.yaml --profile tunnel down`; the front then shows its offline page.

On Windows, `./demo.ps1` is a shortcut: `rebuild` (default, rebuilds `migrate`, `api` and `worker` and brings the stack up), `up`, `down`, `logs` and `status`.

### Security checks

`.github/workflows/seguranca.yml` runs on every push, pull request and weekly (new CVEs appear without a code change): vulnerable NuGet packages (including transitive), SAST with Semgrep (OWASP Top 10 and C# rules), Trivy for dependencies, secrets and Dockerfile misconfiguration, Trivy on the three images (OS and runtime CVEs) and gitleaks over the whole history. The tools run as container images pinned by digest, and every action is pinned by commit SHA. Dependabot (with a 7-day cooldown) keeps NuGet, actions and base images current. CodeQL is left out on purpose: it needs a paid plan while the repository is private.

## Roadmap

- [x] Layered skeleton, entities and initial migration
- [x] Mediator pipeline with tests
- [x] Anonymous session (participant, starting balance, JWT)
- [x] Create auction and place bid (reserved balance, anti-sniping, optimistic concurrency)
- [x] Close auction (Worker) and search with pagination
- [x] Transactional outbox and SignalR for real time (new bid, outbid, auction closed)
- [x] Two-level idempotency (key derived from the data) and expiry of old keys and delivered events
- [x] Bot and cleanup of expired sessions and old auctions in the Worker
- [x] Item data (category, condition), automatic bid and who is watching
- [ ] Concurrency tests against a real SQL Server, and architecture tests
- [x] Front end (separate repository): live list and auction, automatic bid, bid curve, questions to the seller and a "how it works" page
- [x] Containers for the whole stack (`compose.full.yaml`) and CI
- [ ] Public hosting

Made by [Mirai Code](https://miraicode.dev).

## License

All rights reserved. The code is public to be read and evaluated; it is not licensed for reuse or redistribution.
