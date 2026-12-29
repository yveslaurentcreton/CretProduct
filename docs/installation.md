# Installation

CretProduct is one Linux container for `amd64` and `arm64`, with one volume.
You need Docker with its Compose plugin, and one [AI provider](providers.md).

## Start it

<!-- x-release-please-start-version -->

```sh
mkdir cretproduct && cd cretproduct
curl -fsSLO https://raw.githubusercontent.com/yveslaurentcreton/CretProduct/v0.2.0/compose.yaml
docker compose up --detach --wait
```

<!-- x-release-please-end -->

The last command returns when CretProduct answers. Open
<http://localhost:8080>.

The Compose file runs the container with a read-only file system, without Linux
capabilities and as a user without root rights. Only your own machine reaches
it; [On your own network](hosting.md) shows how to share it.

## With Codex

To use your own ChatGPT subscription instead of an API key, take the variant of
the image that holds Codex. In the same folder:

<!-- x-release-please-start-version -->

```sh
curl -fsSLO https://raw.githubusercontent.com/yveslaurentcreton/CretProduct/v0.2.0/compose.codex.yaml
echo 'COMPOSE_FILE=compose.yaml:compose.codex.yaml' > .env
docker compose up --detach --wait
```

<!-- x-release-please-end -->

The `.env` file makes every later `docker compose` command in this folder use
both files. You can switch between the variants at any time; the data stays.

## Add a provider

1. Open **Providers** and press **Add a provider**.
2. Choose the kind, give it a name and a model, and enter its key.
   [AI providers](providers.md) says what to fill in for each kind.
3. Press **Save**, and then **Test**. The test asks one small question that needs
   a web search, so it shows that both the model and its search work.

With Codex there is no key: press **Sign in** and confirm the code that you see
on the page of ChatGPT.

## Look your first product up

1. Open **Look up** and type or scan a barcode, a type number or a name.
2. Choose the product type beside it when you know it. The provider then gets
   one question instead of two, and the answer comes sooner.
3. Press **Look up**. The answer takes from fifteen seconds to a minute,
   depending on the provider.

A known product is answered from storage at once, without the provider.

Next: [what an answer tells you](looking-up.md), or
[using it from another system](api.md).

## Remove it

`docker compose down` stops CretProduct and keeps its data.
`docker compose down --volumes` removes the data as well: the products, the
pictures, the providers and their keys.
