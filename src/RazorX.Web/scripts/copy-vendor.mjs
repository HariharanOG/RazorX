/**
 * copy-vendor.mjs: copies browser libraries from node_modules into wwwroot/lib.
 *
 * Why: ASP.NET Core only serves files under wwwroot. Copying them there (instead of linking a CDN)
 * means the app works offline, and MapStaticAssets fingerprints, compresses and caches them.
 *
 * Runs as `npm run build:vendor` (part of `npm run build`, which `dotnet build` calls).
 * wwwroot/lib is git-ignored; it is regenerated on every build.
 *
 * To add a library: `npm install <pkg> --save-dev`, add a [from, to] pair below, then reference it
 * in App.razor with <script src="@Assets["lib/..."]">.
 */
import { copyFileSync, mkdirSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";

/** Absolute path of the Web project folder (this script lives in <project>/scripts). */
const root = join(dirname(fileURLToPath(import.meta.url)), "..");

/**
 * Files to copy, as [source in node_modules, destination under wwwroot], relative to the project folder.
 * @type {Array<[string, string]>}
 */
const files = [
  ["node_modules/htmx.org/dist/htmx.min.js", "wwwroot/lib/htmx/htmx.min.js"],
];

for (const [from, to] of files) {
  const target = join(root, to);
  mkdirSync(dirname(target), { recursive: true });
  copyFileSync(join(root, from), target);
  console.log(`copied ${from} -> ${to}`);
}
