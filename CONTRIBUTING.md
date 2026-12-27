# Contributing to CretProduct

CretProduct is an MIT-licensed project in early development. Open an issue to
discuss a change before you start on it.

## Run it from source

You need the .NET SDK of [`global.json`](global.json) and the Node.js version of
[`.nvmrc`](src/CretProduct.Web/.nvmrc).

```sh
dotnet run --project src/CretProduct.Api     # the API on http://localhost:5190
npm --prefix src/CretProduct.Web install
npm --prefix src/CretProduct.Web run dev     # the screens, with the API behind them
```

Without a paid provider, start the stand-in, which answers with products that do not
exist. The first lines of the file say how to use it:

```sh
node tests/CretProduct.EndToEnd/stand-in-provider.mjs
```

## Where things are

| Folder | Holds |
| --- | --- |
| `src/CretProduct.Api/Products` | The product types and their attributes, normalizing and comparing values, corrections |
| `src/CretProduct.Api/Lookups` | A lookup from question to document: the questions to the provider, the evidence, the decisions, the covers |
| `src/CretProduct.Api/Providers` | The interface to an AI provider, and a client per kind |
| `src/CretProduct.Api/Pages` | Visiting web pages and pictures safely |
| `src/CretProduct.Web` | The screens |
| `docs`, `website` | The documentation and the site that is made from it |

A new product type is a list in `Products/Types`, added to `ProductTypes`. A new
provider implements `IProviderClient`.

## Test it

```sh
dotnet test --solution CretProduct.slnx
dotnet format --verify-no-changes
npm --prefix src/CretProduct.Web run lint
npm --prefix src/CretProduct.Web run typecheck
```

The end-to-end tests drive the built image through a browser:

```sh
docker build --tag cretproduct:e2e .
npm --prefix tests/CretProduct.EndToEnd ci
npm --prefix tests/CretProduct.EndToEnd test
```

After a change of a product type, write its page of the documentation again with
`UPDATE_DOCS=1 dotnet test --solution CretProduct.slnx`.

## Changes

- Work on a branch named after its kind, such as `feat/camera-scanner` or
  `fix/empty-cover`, and open a pull request into `main`. It is merged as one commit
  when its checks pass.
- Give the pull request a title in the form of
  [Conventional Commits](https://www.conventionalcommits.org): `feat: …`, `fix: …`,
  `docs: …`, `test: …`, `ci: …` or `chore: …`. It becomes a line of the release
  notes, so say what changes for a user.
- Everything in the repository is written in English.

## Documentation and its site

The documentation is written in [`docs/`](docs/README.md), and the
[documentation site](https://yveslaurentcreton.github.io/CretProduct/) is made from
those files: `docs/` is its only source. A new page goes into `docs/` and into the
index `docs/README.md`, which also gives the site its navigation. The site, with its
landing page, is in `website/`. From there:

```sh
npm ci             # install exactly what package-lock.json lists
npm test           # test its scripts
npm run build      # make the pages from docs/ and build the site into dist/
npm run check      # check every link of the build, and that no page loads anything from another host
npm run preview    # serve the build at http://127.0.0.1:4321/CretProduct/
```

Describe what the released version does, and nothing that is only planned. Try every
command and example before you write it down.

## Sample data

The product and everything published with it hold no private data: no name of a real
company, person, account, host or domain, and no key. This holds for code, tests,
documentation, screenshots, commit messages, branch names and pull request texts. The
author's name as copyright holder is the only exception. Public names that the service
itself needs, such as makers, consoles and the sites it visits, are allowed.

Use only these sample values:

| For | Sample values |
| --- | --- |
| Companies and products | Contoso, Fabrikam and Northwind, such as the Contoso Book 17; the game Sky Harbour |
| Barcodes | Those that start with `952`, which GS1 reserves for examples |
| People | Alex Example, Robin Sample |
| Mail addresses and host names | names under `example.com`, `example.org` and `*.example` |
| Ids | zero-padded GUIDs, such as `00000000-0000-0000-0000-000000000001` |

[`scripts/check-private-data.mjs`](scripts/check-private-data.mjs) checks the tracked
files and, with `--commits`, the commit messages.
[`scripts/private-data-samples.json`](scripts/private-data-samples.json) lists every
value it allows, with its reason. It reads the tracked files, so `git add` new files
first:

```sh
node scripts/check-private-data.mjs --commits origin/main..HEAD
```

A maintainer adds `--terms <file>` with a private list of real names, kept outside the
repository. The check reports the place and the number of a term, never the term
itself.

## Releases

Releases are prepared by [Release Please](https://github.com/googleapis/release-please)
from the Conventional Commits on `main`: it keeps a pull request open with the next
version and its release notes. Merging that pull request, after the checks of `main`
pass, creates the tag `v<version>`, the GitHub release, the images
`ghcr.io/yveslaurentcreton/cretproduct:<version>` and `:<version>-codex` for
`linux/amd64` and `linux/arm64`, and the documentation site. The version comes from
`.release-please-manifest.json` only; do not edit it, `CHANGELOG.md` or a version
number by hand.

## Security

Read [`SECURITY.md`](SECURITY.md) to report a vulnerability privately.
