# AI providers

CretProduct does not search by itself. An AI provider searches the web and
reports which page states what; CretProduct [checks and decides](how-it-works.md).
You choose the provider, and can add several and compare them. The first one is
the default until you choose another.

What a provider needs: a model that searches the web and answers in a given form.
For [covers](video-games.md#covers) it also has to look at pictures.

| Kind | You pay | You fill in |
| --- | --- | --- |
| OpenAI or compatible | per use, to the owner of the address | an address, a model and a key |
| Claude API | per use, to Anthropic | a model and a key |
| Codex with a subscription | with your ChatGPT subscription | a model; you sign in with a code |

In measurements with games, one lookup used about 75,000 tokens in, 1,000 tokens
out and two web searches. What that costs depends on the provider and the model.
A [daily maximum](configuration.md) limits it.

## OpenAI or compatible

Leave the address empty for OpenAI itself, or give that of another service that
speaks the [Responses API](https://platform.openai.com/docs/api-reference/responses)
with its `web_search` tool, such as a gateway on your own network. The address
ends before `/responses`, for example `https://ai.example.com/v1`.

An address that only offers chat completions does not work: CretProduct needs the
web search and the list of pages it visited.

**Fast** asks for OpenAI's priority processing, which costs more with an API key.

## Claude API

You need a key of the [Claude API](https://platform.claude.com/). A Claude
subscription does not work here, and there is no address to change.

## Codex with a subscription

This kind is there in the [variant with Codex](installation.md#with-codex). Codex
is OpenAI's own command-line tool; CretProduct starts it for every question, with
nothing but its web search.

1. Add a provider of the kind **Codex with a subscription**, with a model such as
   `gpt-6.1-terra`.
2. Press **Sign in**. You see a page and a code.
3. Open the page, sign in to ChatGPT and enter the code within fifteen minutes.

The login stays in a volume of its own and survives upgrades. When it expires,
CretProduct says so and you sign in again.

A lookup counts for the limits of your subscription, together with everything
else you do with it. **Fast** gives quicker answers; with some models it uses up
the subscription sooner. It is meant for your own use: for a service that others
use, OpenAI recommends an API key.

## Effort

A higher effort lets the model think longer. It costs more and takes longer. In
our measurements `Low` was enough.

## Keys

A key is stored encrypted, never shown again and only sent to the address it was
entered for: when you change the address, you enter the key again. See
[Privacy and security](security.md#keys-and-logins).
