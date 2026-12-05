# Chat and communications — v0.1.1

Added from the user's follow-up request on 27 November 2026. This establishes usable chat and an early networking seam while preserving the local flight simulation.

## Channel design

| Channel | Scope | Current behaviour |
| --- | --- | --- |
| Local | Solar system | Vesper pilots on the same host share messages |
| Global | Universe | Common public conversation |
| Trade | Region | Aster Frontier trade discussion; distinct from market orders |
| Help | Universe | Public questions and assistance |
| Corporation | Corporation membership | Read/send blocked until an authority supplies membership |
| Fleet | Fleet membership | Read/send blocked until an authority supplies membership |
| System | Read-only | Per-pilot flight notices, saved locally even when shared chat is connected |

The current world has one system/region. Core tests supply distinct contexts to verify system, region, corporation and fleet isolation before expanded content exists. The client cannot choose a room identifier or send a claimed sender identity in a message payload. Channel membership is resolved using authority-supplied identity/context. Production gameplay must update this context on travel and membership changes.

## Player controls

Bottom-left tabs switch channels. Enter focuses the composer; Enter again sends. Send button keeps focus in the composer. Esc leaves typing; another Esc saves to the menu. No flight letter shortcuts run while the composer has focus. System and unavailable membership channels disable sending. Drafts are kept if the host is unavailable; the UI never claims delivery without an acknowledgement. Messages are rendered as literal text with selectable, scrollable history and timestamps in the player's system-local timezone.

The original lower-left flight actions moved into the right overview. Pilot/cargo status is now below the system header. The comms panel occupies its own 680×290 design area; graphical review verifies it fits the existing 1440×900 canvas without overlapping other panels.

## Offline and network delivery

Default offline preview uses a per-pilot SQLite database and the same ChatAuthority validation as the host. Its messages are not shared and are not automatically uploaded after connecting. System notices always remain private local history.

Start-ChatHost.cmd launches an optional ASP.NET Core host on 127.0.0.1:5187. Connect switches the panel to shared network history, polled asynchronously every 0.75 seconds with at most one read in flight. Reads return the latest 200 messages. Unchanged text is not reassigned, preserving selection/scroll behaviour when idle. The transport timeout is three seconds and network errors leave the draft intact. Disconnect returns to the offline log. Scene/menu teardown cancels pending requests and discards stale UI responses.

Two clients can exchange real messages, but they do not share ships, ore or wallets. For tests on one PC, use separate new pilots in each game window. This avoids simultaneously operating the same local character save. The first host is deliberately loopback-only; public deployment, account authentication and persistent login sessions are future work.

## Authority and storage

Core ChatAuthority owns channel resolution, membership validation, message validation, rate policy and request deduplication. IChatLog separates authority from storage; MemoryChatLog is a bounded test log and ChatStore is SQLite-backed. IChatTransport separates the UI from in-process versus HTTP delivery. Neither the Godot panel nor HTTP clients supply authoritative actor IDs, room IDs or timestamps for message sends.

Protocol v1 endpoints:

- GET /health: development mode and protocol version.
- POST /sessions: pilot display name and protocol version; issues a temporary server identity and random bearer token.
- GET /channels/{channel}/messages: bounded history for the session's resolved room.
- POST /messages: request GUID, channel ID and text; returns the committed message.

The server rejects unsupported session protocol versions. Sessions expire after eight hours; reconnecting issues a new temporary actor identity. No account verification exists, so display names are not verified identities. Host startup always binds IPv4 loopback and does not follow arbitrary external URL configuration. Browser Origin requests are rejected. No token is written to disk or logged by application code.

Messages contain message/request GUIDs, monotonic sequence, room/channel, server sender identity/name, UTC timestamp and text. SQLite has unique constraints on message ID and (sender, request), plus an index on room/sequence. Parameterised inserts commit before returning acknowledgement. Repeating an identical request under the same identity returns its original result without another insert or rate charge; reusing the ID for different content is rejected. SQLite-backed deduplication survives authority recreation if the trusted identity is retained; development sessions themselves do not survive a server restart.

Limits: 1–400 UTF-16 characters after trimming, no embedded control characters or multiline text, five new messages per ten seconds per actor, 4 KiB request body, 64 concurrent development sessions and 200 displayed messages per channel. Rendering disables BBCode; markup-looking input stays literal. Chat history databases are independent of the character schema, so existing flight saves require no migration.

## Verification and next steps

Tests cover invalid/overlength text, rate recovery, idempotency, persisted history, read-only System, unknown channels, private membership, room separation and actual HTTP exchange between two clients. HTTP tests use an ephemeral loopback port and stop their own host. Godot smoke checks message composition, tabs, saved history and flight hotkey isolation, followed by the original mining/selling loop. An additional Godot network mode connects its real chat panel, sends to an HTTP peer and displays the peer's reply.

Next: authenticated account-to-pilot sessions; authority-driven travel and membership updates; direct conversations, player blocking/reporting/moderation; configurable panels/font size; unread indicators; incremental/event delivery and history retention/archival. These are remaining multiplayer features, not implemented claims.

Implementation references: [ASP.NET Core minimal APIs](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/minimal-apis?view=aspnetcore-8.0) and [Godot 4.5 LineEdit input/focus behaviour](https://docs.godotengine.org/en/4.5/classes/class_lineedit.html).
