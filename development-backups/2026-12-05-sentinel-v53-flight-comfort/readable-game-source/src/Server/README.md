# Authoritative host development

The first ASP.NET Core host implements scoped chat on 127.0.0.1:5187. Run Start-ChatHost.cmd. Server-issued ephemeral identities, random bearer tokens, membership validation, rate limits, request IDs and SQLite message history establish an early authority boundary. Sessions expire after eight hours; reconnect creates a new development identity. No real account login or gameplay state is hosted yet.

Program.Build accepts an injected chat log and port for actual HTTP integration tests. Normal startup uses saves/chat-host.db. The server always binds loopback, ignores external URL configuration, and rejects browser Origin requests. No firewall or public deployment is configured. See docs/CHAT.md for scope and planned growth.
