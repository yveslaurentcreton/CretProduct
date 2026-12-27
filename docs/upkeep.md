# Backup, restore and upgrade

## What to keep

Everything is in the volume `data`: the products with their evidence, your
corrections and choices, the pictures, and the providers with their encrypted keys.
Without a backup you lose what you corrected; the rest can be looked up again.

A copy of this volume is a secret: it holds the keys of your providers and what
decrypts them.

## Back up

Stop CretProduct, so that nothing is written, copy the volume and start it again:

```sh
docker compose stop
docker run --rm --volume cretproduct_data:/data:ro --volume "$PWD:/backup" busybox \
  sh -c "umask 077 && tar -czf /backup/cretproduct-data.tar.gz -C /data . && chown $(id -u):$(id -g) /backup/cretproduct-data.tar.gz"
docker compose start
```

The file is yours, and nobody else can read it.

The login of Codex does not need a backup: you sign in again.

## Restore

On a machine with the same `compose.yaml`, before the first start or after
`docker compose down --volumes`:

```sh
docker compose create
docker run --rm --volume cretproduct_data:/data --volume "$PWD:/backup:ro" busybox \
  sh -c 'tar -xzf /backup/cretproduct-data.tar.gz -C /data && chown -R 1654:1654 /data'
docker compose up --detach --wait
```

## Upgrade

The [releases](https://github.com/yveslaurentcreton/CretProduct/releases) say what
changed. Every release has its own version tag, which never moves, and there is no
tag `latest`: you decide when you upgrade.

1. Make a backup.
2. Put the new version behind `image:` in your Compose file.
3. Run `docker compose up --detach --wait`.

CretProduct adapts its database when it starts. An older version cannot read a newer
database: to go back, restore the backup.

Products that you looked up before profit from new rules and attributes at once,
because an answer is made from the stored evidence each time you open it. A new
attribute is empty until you look the product up again.
