# Configuration

Set these as environment variables of the container. Providers are not here: you
manage them on screen.

| Variable | Default | Meaning |
| --- | --- | --- |
| `AllowedHosts` | `*` | Host names or IP addresses under which CretProduct answers, separated by `;`. See [On your own network](hosting.md#on-a-network-you-trust) |
| `Lookups__MaximumPerDay` | `50` | Lookups that call a provider, in any 24 hours. `0` refuses every new one. Answers from storage do not count |
| `Lookups__MaximumAtOnce` | `2` | Lookups that run at the same time, from 1 to 10. The others wait |
| `Lookups__Country` | none | Two capital letters, such as `BE`: which country version of a product you mean, for example its keyboard |
| `Providers__TimeoutSeconds` | `240` | How long one question to a provider may take, from 10 to 900. A lookup asks one to three questions |
| `Codex__Enabled` | `false`; `true` in the variant with Codex | Offers Codex as a kind of provider |
| `Codex__Executable` | `codex`; set in the variant with Codex | Where Codex is installed |
| `Codex__Home` | none | The folder with the login of Codex. Without it, Codex uses `CODEX_HOME`, which is `/codex` in the variant with Codex |
| `Data__Directory` | `/data` in the container | Where everything is stored |

A value that is not allowed stops the container at its start; the log says which one.

## Port and volumes

The container listens on port `8080`, with plain HTTP. `/health` answers `Healthy`
when CretProduct runs.

| Volume | Holds |
| --- | --- |
| `/data` | The database `lookups.db`, the pictures in `images` and the key ring in `keys` |
| `/codex` | Only in the variant with Codex: its login |

CretProduct writes nothing else but temporary files in `/tmp`, so the rest of the
file system can be read-only. It runs as the user `1654`.
