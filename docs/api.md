# From another system

Everything that the screens do goes through one HTTP API, so your own application can
do it too. The whole API is described at `/openapi/v1.json` of your own instance.

There is no key to call it. With a [sign-in in front](hosting.md#with-https-and-a-sign-in),
your application signs in there.

## Look a product up

Start a lookup:

```sh
curl -X POST http://localhost:8080/api/lookups \
  -H 'Content-Type: application/json' \
  -d '{ "query": "9520000123451", "type": "laptop" }'
```

A known product answers `200` with the whole document. A new one answers `202`: the
lookup runs in the background, and the document says how far it is. Read it every
second or so, until `status` is no longer `queued` or `running`:

```sh
curl http://localhost:8080/api/lookups/<id>
```

| In the request | Meaning |
| --- | --- |
| `query` | A barcode, a type number or a name |
| `type` | The key of a [product type](product-types.md). Leave it out when you do not know it; that takes longer |
| `refresh` | `true` asks the provider again for a known product |
| `providerId` | Another provider than the default one |

| Answer | Meaning |
| --- | --- |
| `400` | The question or the type is not valid, for example a barcode with a wrong check digit. `errors` says which |
| `409` | There is no provider yet |
| `429` | The daily maximum is reached. Known products still answer |

## The document

Every lookup has the same document, whatever the product, the provider or the outcome.
All fields are always there.

```jsonc
{
  "id": "00000000-0000-0000-0000-000000000001",
  "status": "found",
  "query": "9520000123451",
  "fromStorage": false,
  "progress": null,
  "doubts": [],
  "error": null,
  "product": {
    "id": "00000000-0000-0000-0000-000000000002",
    "type": "laptop",
    "name": "Contoso Book 17",
    "brand": "Contoso",
    "model": "Book 17",
    "mpn": "CB17-512",
    "eans": ["9520000123451"]
  },
  "versions": [],
  "attributes": [
    {
      "key": "wifi",
      "value": "Wi-Fi 5",
      "unit": null,
      "certainty": "confirmed",
      "sources": [1, 2],
      "deviations": [{ "value": "Wi-Fi 6E", "sources": [3] }]
    }
    // … every attribute of the type, always in the same order
  ],
  "images": [
    {
      "url": "/api/images/3f2a….jpg", "width": 1200, "height": 900, "source": 1,
      "view": null, "version": null, "seen": null, "chosen": false
    }
  ],
  "sources": [
    { "id": 1, "url": "https://contoso.example/book-17", "title": "Contoso Book 17", "kind": "manufacturer", "code": "seen" }
    // …
  ],
  "run": {
    "provider": "OpenAI",
    "model": "gpt-6.1-terra",
    "finishedAt": "2026-12-27T11:02:11+00:00",
    "durationMs": 21211,
    "usage": { "inputTokens": 61234, "outputTokens": 1120, "searches": 2 }
  }
}
```

| Field | Meaning |
| --- | --- |
| `status` | `queued`, `running`, `found`, `uncertain`, `notFound` or `failed` |
| `progress` | While it runs: the `step` (`identify`, `specify`, `check` or `cover`) and the number of `searches`. During `cover` the rest of the document is filled in |
| `doubts` | Why it is uncertain: `codeNotSeen` (the exact code was not found on a page), `oneSource` (less than half of the values stand on two sites), `severalMatches` (the question fits several versions) |
| `error` | Why it failed, for a person to read |
| `product.mpn` | The type number of the maker, the code on a game, or the catalogue number of an album. `null` when it is not known |
| `versions` | What the question may mean when it fits several versions, with `product` as the best guess. Each has a `name` that sets it apart, `mpn`, `ean`, the `query` that leads to exactly that version, and a `productId` when it is stored already |
| `attributes[].value` | Text, a number, or `true` or `false`; the [product type](product-types.md) says which. `null` when it is not known. A date is `2007-11-16`, `2007-11` or `2007` |
| `attributes[].certainty` | `confirmed`, `single`, `disputed`, `corrected` (by hand) or `null` |
| `attributes[].sources` | The `id` of each page in `sources` that states the value |
| `attributes[].deviations` | What other pages say instead |
| `images` | The first one is the picture of the product; the others are there to choose from. `source` is `null` for a picture that someone added |
| `images[].view`, `version`, `seen` | Covers only: `front` or `box`; whether it is this version (`same`, `unclear` or `different`); and what is visible on it |
| `sources[].kind` | `manufacturer`, `shop`, `database` or `other` |
| `sources[].code` | `seen` (CretProduct found the exact code on the page), `reported` (only the provider says so) or `no` |

A `value` or `unit` never changes its form within an attribute, so you can store it as
it is. New fields and new values of a list may appear in a later version; ignore what
you do not know.

## Choose for the user

When the status is `uncertain`, your application can show the options and pass the
choice on:

| The user chooses | Your application calls |
| --- | --- |
| A version | `POST /api/lookups` with the `query` of that version |
| A value | `PUT /api/products/{id}/corrections/{key}` with `{ "value": … }` |
| A picture | `PUT /api/products/{id}/image` with `{ "address": … }`: the `url` of one of the pictures, or the address of a picture or page on the web |

The last two answer with the new document. `DELETE` on the same address undoes them.

## What else there is

| Call | Gives |
| --- | --- |
| `GET /api/products` | The known products, the newest first |
| `GET /api/products/{id}` | The document of one product |
| `GET /api/product-types` | Every type with its attributes, forms, units and choices |
| `GET /api/images/{name}` | A picture. Its content never changes, so you can keep it |
| `GET /api/about` | The version, and how many of today's lookups are used |
| `GET /health` | `Healthy` |

## A small client

The same in Python, with nothing but its standard library:

```python
import json, time, urllib.request

BASE = "http://localhost:8080"

def call(path, body=None):
    data = None if body is None else json.dumps(body).encode()
    request = urllib.request.Request(BASE + path, data, {"Content-Type": "application/json"})
    with urllib.request.urlopen(request) as response:
        return json.load(response)

def look_up(query, type=None):
    document = call("/api/lookups", {"query": query, "type": type})
    while document["status"] in ("queued", "running"):
        time.sleep(1)
        document = call(f"/api/lookups/{document['id']}")
    return document

document = look_up("9520000123451", "laptop")
print(document["status"], document["product"] and document["product"]["name"])
for attribute in document["attributes"]:
    if attribute["value"] is not None:
        print(attribute["key"], attribute["value"], attribute["unit"] or "", attribute["certainty"])
```
