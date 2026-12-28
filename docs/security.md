# Privacy and security

## What leaves your network

CretProduct opens connections to these places only, and needs none from the
internet:

| To | What for | What it learns |
| --- | --- | --- |
| Your provider | Every new lookup and every test | The question, the product type and country, the pages found so far, and for a game, film, album or book the pictures of its cover |
| The pages that the provider reports | Looking for the exact code and a picture | That someone at your address opens that page. The visitor calls itself `ProductPageReader` |
| `gamesdb.launchbox-app.com` and `images.launchbox-app.com` | Covers, for a video game only | That someone at your address opens the page of that game |

With Codex, the provider is OpenAI, at `chatgpt.com` and `auth.openai.com`.

There is no telemetry and no check for updates.

## Pages cannot lead it into your network

The addresses of pages and pictures come from an AI and from other people's pages.
CretProduct visits public addresses on ports 80 and 443 only. It checks the address to
which it really connects, at every redirect as well, so a name that leads to a device
on your own network is refused. The address of a provider is yours to choose, and may
be on your own network.

What a web page says is data for the provider, never an instruction. Codex runs without
its tools for commands, files and apps, so a page has nothing to misuse.

## Keys and logins

- The keys of providers are stored encrypted and never shown again, and do not appear
  in the log.
- What decrypts them stands in the same volume. That protects a copied database file,
  not a copy of the whole volume.
- When the address of a provider changes, its key is dropped, so nobody can have it
  sent elsewhere.
- The login of Codex stands in the volume `codex`, as Codex stores it.

## What it does not do

- **It has no sign-in.** Everyone who reaches it can use it and change its providers.
  See [On your own network](hosting.md).
- **It does not encrypt its connection.** Put a reverse proxy with HTTPS in front of
  it on a network that you do not trust.

To report a vulnerability, see
[SECURITY.md](../SECURITY.md).
