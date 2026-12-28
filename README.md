<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="website/src/assets/mark-dark.svg">
    <img src="website/src/assets/mark-light.svg" width="80" height="80" alt="CretProduct logo">
  </picture>
</p>

<h1 align="center">CretProduct</h1>

<p align="center"><strong>Finds one specific product and brings back everything about it.</strong></p>

<p align="center">
  <a href="https://github.com/yveslaurentcreton/CretProduct/releases/latest"><img src="https://img.shields.io/github/v/release/yveslaurentcreton/CretProduct?label=release&amp;color=7f2fb0" alt="Latest release"></a>
  <a href="https://github.com/yveslaurentcreton/CretProduct/actions/workflows/release.yml"><img src="https://img.shields.io/github/actions/workflow/status/yveslaurentcreton/CretProduct/release.yml?branch=main&amp;label=checks" alt="Status of the checks on main"></a>
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-5d5767" alt="License: MIT"></a>
</p>

<p align="center">
  <a href="https://yveslaurentcreton.github.io/CretProduct/"><strong>Read the documentation →</strong></a>
  &nbsp;·&nbsp;
  <a href="https://yveslaurentcreton.github.io/CretProduct/installation/">Installation</a>
  &nbsp;·&nbsp;
  <a href="https://github.com/yveslaurentcreton/CretProduct/releases">Releases</a>
</p>

Give CretProduct a barcode, a type number or a name. An AI of your choice searches the web, CretProduct [checks what the pages say](https://yveslaurentcreton.github.io/CretProduct/how-it-works/), and you get the same document every time: what the product is, its attributes in fixed units, its picture, and for every value how certain it is and which pages say so.

- **Compare line by line.** Laptops, phones, tablets, monitors, printers, video games, films, albums and books each have [their own fixed attributes](https://yveslaurentcreton.github.io/CretProduct/product-types/).
- **Doubt is visible.** When pages disagree or a barcode fits several versions, [you see the options and choose](https://yveslaurentcreton.github.io/CretProduct/looking-up/#when-something-is-in-doubt).
- **Your server, your AI.** One container, with OpenAI or a compatible address, Claude, or [Codex with your own ChatGPT subscription](https://yveslaurentcreton.github.io/CretProduct/providers/).
- **Made to connect.** [One HTTP API](https://yveslaurentcreton.github.io/CretProduct/api/) for the screens and for your own systems.

## Get started

CretProduct is one Linux container. On a machine with Docker and its Compose plugin:

<!-- x-release-please-start-version -->

```sh
mkdir cretproduct && cd cretproduct
curl -fsSLO https://raw.githubusercontent.com/yveslaurentcreton/CretProduct/v0.1.1/compose.yaml
docker compose up --detach --wait
```

<!-- x-release-please-end -->

Open <http://localhost:8080>, add a provider and look something up. [Installation](https://yveslaurentcreton.github.io/CretProduct/installation/) explains each step, and [On your own network](https://yveslaurentcreton.github.io/CretProduct/hosting/) shows how to share it with HTTPS and a sign-in in front.

CretProduct is in early development.

## Documentation

**[The documentation site](https://yveslaurentcreton.github.io/CretProduct/)** covers installing, hosting, using and connecting CretProduct. Its pages are written in [`docs/`](docs/README.md).

[Contributing](CONTRIBUTING.md) · [Security policy](SECURITY.md) · [License](LICENSE): MIT
