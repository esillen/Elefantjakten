import {
  readFileSync,
  readdirSync,
  unlinkSync,
  writeFileSync,
} from "node:fs";
import { join } from "node:path";
import { brotliDecompressSync } from "node:zlib";

const releaseDirectory = process.argv[2] ?? "Release";
const buildDirectory = join(releaseDirectory, "Build");
const compressedFiles = readdirSync(buildDirectory).filter((file) =>
  file.endsWith(".br"),
);

for (const file of compressedFiles) {
  const source = join(buildDirectory, file);
  const destination = source.slice(0, -3);
  writeFileSync(destination, brotliDecompressSync(readFileSync(source)));
  unlinkSync(source);
}

const indexPath = join(releaseDirectory, "index.html");
const index = readFileSync(indexPath, "utf8")
  .replaceAll('.br"', '"')
  .replaceAll(".br'", "'");
writeFileSync(indexPath, index);

console.log(`Prepared ${compressedFiles.length} Brotli files for GitHub Pages.`);
