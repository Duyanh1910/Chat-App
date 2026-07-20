# ChatApp Bruno collection

## Setup

1. Copy `.env.example` to `.env` and replace the login credentials.
2. Open this `bruno` directory as a collection and select the `Local` environment.
3. Run `Authentication/Login`, then `Authentication/Get CSRF Token` before any mutating request.

Bruno keeps the `ChatApp.Auth` and anti-forgery cookies in its cookie jar. Response scripts also save `conversationId`, `messageId`, `attachmentId`, and `csrfToken` as runtime variables for subsequent requests.

The collection can also be run from the CLI:

```bash
cd bruno
cp .env.example .env
npx --yes @usebruno/cli run Authentication/01-Login.bru Authentication/02-Get-CSRF-Token.bru --env Local
```

`SignalR/Negotiate` verifies the authenticated hub handshake and stores the returned connection token. SignalR is not a plain WebSocket protocol: after negotiating, a SignalR client must connect to `/hubs/chat`, invoke `JoinConversation(conversationId)`, and subscribe to `MessageReceived` and `ReactionUpdated`.
