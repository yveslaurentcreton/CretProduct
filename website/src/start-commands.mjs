// The commands that start CretProduct, as the section "Start it" of docs/installation.md gives them, for the release
// this site documents. scripts/start-commands.test.mjs fails when the two differ.

import { repository, version } from "../site.mjs";

export const startCommands = [
  "mkdir cretproduct && cd cretproduct",
  `curl -fsSLO ${repository.replace("github.com", "raw.githubusercontent.com")}/v${version}/compose.yaml`,
  "docker compose up --detach --wait",
];
