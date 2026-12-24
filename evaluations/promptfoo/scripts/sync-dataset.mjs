import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const root = path.resolve(__dirname, '..');
const jsonPath = path.join(root, 'datasets', 'hush_moderation_cases.json');
const yamlPath = path.join(root, 'datasets', 'promptfoo_tests.yaml');

const cases = JSON.parse(fs.readFileSync(jsonPath, 'utf8'));

function yq(value) {
  return JSON.stringify(value);
}

const lines = [
  '# AUTO-GENERATED from datasets/hush_moderation_cases.json by scripts/sync-dataset.mjs',
  '# Do not edit manually. Update hush_moderation_cases.json and re-run sync-dataset.mjs.',
  ''
];

for (const c of cases) {
  lines.push(`- description: ${yq(`[${c.id}] (${c.group}) ${c.explanation}`)}`);
  lines.push('  vars:');
  lines.push(`    case_id: ${yq(c.id)}`);
  lines.push(`    group: ${yq(c.group)}`);
  lines.push(`    letter: ${yq(c.letter)}`);
  lines.push(`    expected_categories: ${JSON.stringify(c.expected_categories)}`);
  lines.push(`    expected_severity: ${yq(c.expected_severity)}`);
  lines.push(`    expected_decision: ${yq(c.expected_decision)}`);
  lines.push(`    allowed_decisions: ${JSON.stringify(c.allowed_decisions || [c.expected_decision])}`);
  lines.push(`    expected_pii: ${c.expected_pii}`);
  lines.push(`    expected_support: ${c.expected_support}`);
  lines.push(`    expected_support_type: ${yq(c.expected_support_type || 'none')}`);
  lines.push(`    explanation: ${yq(c.explanation)}`);
  lines.push('');
}

fs.writeFileSync(yamlPath, lines.join('\n'), 'utf8');
console.log(`Synced ${cases.length} synthetic cases -> ${yamlPath}`);
