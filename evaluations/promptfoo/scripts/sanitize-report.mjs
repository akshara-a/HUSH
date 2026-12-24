import fs from 'node:fs';

const targetPath = process.argv[2] || 'reports/latest-results.json';
if (!fs.existsSync(targetPath)) {
  console.log(`Nothing to sanitize: ${targetPath} not found.`);
  process.exit(0);
}

const raw = fs.readFileSync(targetPath, 'utf8');
const sanitized = raw.replace(/"basePath"\s*:\s*"[^"]+"/g, '"basePath": "."');

// Also strip current working directory if it appears anywhere (both slash styles)
const cwdWin = process.cwd().replace(/\\/g, '\\\\');
const cwdPosix = process.cwd().replace(/\\/g, '/');
const cleaned = sanitized
  .split(cwdWin).join('.')
  .split(process.cwd()).join('.')
  .split(cwdPosix).join('.');

fs.writeFileSync(targetPath, cleaned, 'utf8');
console.log(`Sanitized local paths in ${targetPath}`);
