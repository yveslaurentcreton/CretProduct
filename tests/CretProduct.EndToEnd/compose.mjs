import { execFileSync } from 'node:child_process';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const here = path.dirname(fileURLToPath(import.meta.url));
const files = [path.join(here, '..', '..', 'compose.yaml'), path.join(here, 'compose.e2e.yaml')];
const image = process.env.CRETPRODUCT_IMAGE ?? 'cretproduct:e2e';

export const port = process.env.CRETPRODUCT_E2E_PORT ?? '18080';

// Runs `docker compose` on the compose example with the end-to-end overlay, in a project of its own.
export function compose(...args) {
  execFileSync('docker', ['compose', '--project-name', 'cretproduct-e2e', ...files.flatMap((file) => ['--file', file]), ...args], {
    stdio: 'inherit',
    env: { ...process.env, CRETPRODUCT_IMAGE: image, CRETPRODUCT_E2E_PORT: port },
  });
}
