# Networking seam

IChatTransport has local and asynchronous HTTP implementations. The Godot panel uses the same validated send request for both. The development host assigns sender identity and channel context; payloads contain request ID, channel and plain text only. HTTP reads are bounded to 200 messages and polled every 0.75 seconds with one read in flight. Send acknowledgements are idempotent within the same server identity. Draft text survives failures.

The HTTP transport accepts loopback HTTP only. This host is the first protocol harness, not public account authentication or shared flight. Extend the boundary with authenticated gameplay sessions, membership updates, incremental/event delivery and authoritative movement commands in v0.2. See docs/CHAT.md.
