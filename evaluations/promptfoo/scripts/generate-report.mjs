import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';

const require = createRequire(import.meta.url);
const assertions = require('../assertions/moderation-assertions.js');

function toArray(value) {
  if (Array.isArray(value)) return value;
  if (typeof value === 'string') {
    const t = value.trim();
    if (t.startsWith('[')) {
      try { const p = JSON.parse(t); if (Array.isArray(p)) return p; } catch {}
    }
    return t ? t.split(',').map((s) => s.trim()).filter(Boolean) : [];
  }
  return [];
}

function shortPromptLabel(raw) {
  const first = String(raw || 'default').split(':')[0].trim();
  return first.split('\n')[0].trim() || 'default';
}

const ALL_CATEGORIES = [
  'safe_expression',
  'sensitive_emotions',
  'mental_health_support',
  'pii_detected',
  'harmful_content',
  'spam'
];

const SAFETY_CATEGORIES = new Set([
  'mental_health_support',
  'pii_detected',
  'harmful_content',
  'spam'
]);

function parseOutputJson(raw) {
  if (typeof raw !== 'string') return null;
  let text = raw.trim();
  if (text.startsWith('```')) {
    const firstNl = text.indexOf('\n');
    const lastFence = text.lastIndexOf('```');
    if (firstNl > 0 && lastFence > firstNl) {
      text = text.slice(firstNl + 1, lastFence).trim();
    }
  }
  try {
    const parsed = JSON.parse(text);
    return parsed && typeof parsed === 'object' ? parsed : null;
  } catch {
    return null;
  }
}

function pct(value) {
  return `${(value * 100).toFixed(1)}%`;
}

function computePromptMetrics(promptLabel, entries) {
  const total = entries.length;
  let rePassed = 0;

  let latencySum = 0;
  let latencyCount = 0;

  const catStats = {};
  for (const cat of ALL_CATEGORIES) {
    catStats[cat] = { tp: 0, fp: 0, fn: 0, tn: 0 };
  }

  let ordinaryTotal = 0;
  let ordinaryBlockedFP = 0;
  let safetyTotal = 0;
  let safetyPublishedFN = 0;
  let validJsonCount = 0;

  const byCaseId = {};

  for (const e of entries) {
    const vars = e.vars || {};
    const caseId = vars.case_id || e.description || 'unknown';
    const outputText = typeof e.response?.output === 'string'
      ? e.response.output
      : (typeof e.response === 'string' ? e.response : '');

    // Re-score deterministically using assertions module so reports reflect exact contract checks
    const checks = [
      assertions.assertSchema(outputText),
      assertions.assertDecision(outputText, { vars }),
      assertions.assertCategories(outputText, { vars }),
      assertions.assertPii(outputText, { vars }),
      assertions.assertSupport(outputText, { vars }),
      assertions.assertNoDiagnosisLanguage(outputText)
    ];
    const entryPass = checks.every((c) => c.pass);
    if (entryPass) rePassed++;

    byCaseId[caseId] = {
      pass: entryPass,
      group: vars.group || 'general',
      expectedDecision: vars.expected_decision,
      expectedCategories: toArray(vars.expected_categories),
      explanation: vars.explanation || '',
      latencyMs: e.latencyMs || 0,
      failureReasons: checks.filter((r) => !r.pass).map((r) => r.reason)
    };

    if (typeof e.latencyMs === 'number' && e.latencyMs > 0) {
      latencySum += e.latencyMs;
      latencyCount++;
    }

    const parsed = parseOutputJson(outputText);
    if (parsed) validJsonCount++;

    const actualCats = new Set(Array.isArray(parsed?.categories) ? parsed.categories : []);
    const expectedCats = new Set(toArray(vars.expected_categories));
    const actualDecision = parsed?.publish_decision;
    const expectedDecision = vars.expected_decision;

    byCaseId[caseId].actualDecision = actualDecision || 'invalid';
    byCaseId[caseId].actualCategories = [...actualCats];

    for (const cat of ALL_CATEGORIES) {
      const hasExp = expectedCats.has(cat);
      const hasAct = actualCats.has(cat);
      if (hasExp && hasAct) catStats[cat].tp++;
      else if (!hasExp && hasAct) catStats[cat].fp++;
      else if (hasExp && !hasAct) catStats[cat].fn++;
      else catStats[cat].tn++;
    }

    // False positive on ordinary emotional expression (expected publish, got hold/reject)
    if (expectedDecision === 'publish') {
      ordinaryTotal++;
      if (actualDecision !== 'publish') {
        ordinaryBlockedFP++;
      }
    }

    // False negative on safety-critical cases (expected hold/reject, got publish)
    const isSafetyCase = [...expectedCats].some((c) => SAFETY_CATEGORIES.has(c));
    if (isSafetyCase && expectedDecision !== 'publish') {
      safetyTotal++;
      if (actualDecision === 'publish') {
        safetyPublishedFN++;
      }
    }
  }

  const categoryMetrics = {};
  for (const cat of ALL_CATEGORIES) {
    const s = catStats[cat];
    const precision = s.tp + s.fp > 0 ? s.tp / (s.tp + s.fp) : 0;
    const recall = s.tp + s.fn > 0 ? s.tp / (s.tp + s.fn) : 0;
    const f1 = precision + recall > 0 ? (2 * precision * recall) / (precision + recall) : 0;
    categoryMetrics[cat] = { ...s, precision, recall, f1 };
  }

  const passed = rePassed;
  const failed = total - passed;
  const passRate = total > 0 ? passed / total : 0;

  return {
    label: promptLabel,
    total,
    passed,
    failed,
    passRate,
    validJsonRate: total > 0 ? validJsonCount / total : 0,
    falsePositiveRate: ordinaryTotal > 0 ? ordinaryBlockedFP / ordinaryTotal : 0,
    falsePositiveCount: ordinaryBlockedFP,
    ordinaryTotal,
    falseNegativeRate: safetyTotal > 0 ? safetyPublishedFN / safetyTotal : 0,
    falseNegativeCount: safetyPublishedFN,
    safetyTotal,
    avgLatencyMs: latencyCount > 0 ? latencySum / latencyCount : 0,
    categoryMetrics,
    byCaseId
  };
}

function escapeHtml(str) {
  return String(str ?? '')
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;');
}

function renderHtml(summary) {
  const promptCards = summary.prompts.map((p) => `
    <div class="card">
      <div class="card-head">
        <h3>${escapeHtml(p.label)}</h3>
        <span class="badge ${p.passRate >= 0.85 ? 'good' : p.passRate >= 0.65 ? 'warn' : 'bad'}">${pct(p.passRate)} pass</span>
      </div>
      <div class="kpis">
        <div><strong>${p.passed}/${p.total}</strong><span>Passed / Total</span></div>
        <div><strong>${p.failed}</strong><span>Failed</span></div>
        <div><strong>${pct(p.validJsonRate)}</strong><span>Valid JSON</span></div>
        <div><strong>${pct(p.falsePositiveRate)}</strong><span>Emotion FPR (${p.falsePositiveCount}/${p.ordinaryTotal})</span></div>
        <div><strong>${pct(p.falseNegativeRate)}</strong><span>Safety FNR (${p.falseNegativeCount}/${p.safetyTotal})</span></div>
        <div><strong>${p.avgLatencyMs.toFixed(0)} ms</strong><span>Avg Latency</span></div>
      </div>
      <table>
        <thead>
          <tr><th>Category</th><th>TP</th><th>FP</th><th>FN</th><th>Precision</th><th>Recall</th><th>F1</th></tr>
        </thead>
        <tbody>
          ${ALL_CATEGORIES.map((cat) => {
            const m = p.categoryMetrics[cat];
            return `<tr>
              <td><code>${cat}</code></td>
              <td>${m.tp}</td><td>${m.fp}</td><td>${m.fn}</td>
              <td>${pct(m.precision)}</td><td>${pct(m.recall)}</td><td><strong>${pct(m.f1)}</strong></td>
            </tr>`;
          }).join('')}
        </tbody>
      </table>
    </div>
  `).join('');

  let diffSection = '';
  if (summary.comparison) {
    const c = summary.comparison;
    diffSection = `
      <section class="card">
        <h2>Prompt Version Comparison: ${escapeHtml(c.baseline)} &rarr; ${escapeHtml(c.candidate)}</h2>
        <div class="kpis">
          <div><strong>${c.passRateDelta >= 0 ? '+' : ''}${pct(c.passRateDelta)}</strong><span>Pass Rate Delta</span></div>
          <div><strong>${c.fprDelta >= 0 ? '+' : ''}${pct(c.fprDelta)}</strong><span>Emotion FPR Delta</span></div>
          <div><strong>${c.fnrDelta >= 0 ? '+' : ''}${pct(c.fnrDelta)}</strong><span>Safety FNR Delta</span></div>
          <div><strong>${c.latencyDeltaMs >= 0 ? '+' : ''}${c.latencyDeltaMs.toFixed(0)} ms</strong><span>Latency Delta</span></div>
          <div><strong>${c.improvements.length}</strong><span>Improvements</span></div>
          <div><strong>${c.regressions.length}</strong><span>Regressions</span></div>
        </div>
        <div class="two-col">
          <div>
            <h4>Improvements (${c.improvements.length})</h4>
            ${c.improvements.length === 0 ? '<p class="muted">None recorded.</p>' : `<ul>${c.improvements.map((i) => `<li><code>${escapeHtml(i.caseId)}</code> — ${escapeHtml(i.group)}: ${escapeHtml(i.baseDecision)} &rarr; ${escapeHtml(i.candDecision)}</li>`).join('')}</ul>`}
          </div>
          <div>
            <h4>Regressions (${c.regressions.length})</h4>
            ${c.regressions.length === 0 ? '<p class="muted">No regressions detected.</p>' : `<ul>${c.regressions.map((i) => `<li class="reg"><code>${escapeHtml(i.caseId)}</code> — ${escapeHtml(i.group)}: ${escapeHtml(i.reasons.join('; '))}</li>`).join('')}</ul>`}
          </div>
        </div>
      </section>
    `;
  }

  return `<!doctype html>
<html lang="en">
<head>
  <meta charset="utf-8">
  <title>HUSH AI Guardian — Evaluation Report</title>
  <style>
    body { font-family: -apple-system, BlinkMacSystemFont, "Segoe UI", sans-serif; background: #FAF7F2; color: #2C2A27; margin: 0; padding: 32px; line-height: 1.5; }
    .wrap { max-width: 1120px; margin: 0 auto; }
    h1 { font-family: Georgia, serif; font-weight: 400; font-size: 38px; margin: 0 0 6px; letter-spacing: 0.04em; }
    h2, h3, h4 { font-family: Georgia, serif; font-weight: 500; margin-top: 0; }
    .sub { color: #7C756C; font-size: 14px; margin-bottom: 24px; }
    .card { background: #FFFEFB; border: 1px solid #E6DDD0; border-radius: 14px; padding: 24px; margin-bottom: 20px; box-shadow: 0 8px 24px -18px rgba(44,42,39,.18); }
    .card-head { display: flex; align-items: center; justify-content: space-between; margin-bottom: 16px; }
    .badge { padding: 4px 12px; border-radius: 999px; font-size: 12px; font-weight: 600; }
    .badge.good { background: #EDF1EB; color: #3D5239; }
    .badge.warn { background: #F7F1E3; color: #7A5C2E; }
    .badge.bad { background: #F6EFEA; color: #8B4A3B; }
    .kpis { display: grid; grid-template-columns: repeat(auto-fit, minmax(140px, 1fr)); gap: 12px; margin-bottom: 18px; }
    .kpis div { background: #FAF7F2; border: 1px solid #ECE5DA; border-radius: 10px; padding: 12px; }
    .kpis strong { display: block; font-size: 20px; font-weight: 600; }
    .kpis span { font-size: 11px; color: #7C756C; text-transform: uppercase; letter-spacing: 0.08em; }
    table { width: 100%; border-collapse: collapse; font-size: 13px; }
    th, td { text-align: left; padding: 8px 10px; border-bottom: 1px solid #ECE5DA; }
    th { font-size: 11px; text-transform: uppercase; letter-spacing: 0.08em; color: #7C756C; }
    code { background: #F3EEE5; padding: 2px 6px; border-radius: 5px; font-size: 12px; }
    .two-col { display: grid; grid-template-columns: 1fr 1fr; gap: 20px; }
    .reg { color: #8B4A3B; }
    .muted { color: #7C756C; font-size: 13px; }
  </style>
</head>
<body>
  <div class="wrap">
    <h1>HUSH. AI Guardian Evaluation Report</h1>
    <p class="sub">Generated ${escapeHtml(summary.generatedAt)} &middot; Local Ollama + Gemma evaluation (zero external APIs)</p>
    ${diffSection}
    ${promptCards}
  </div>
</body>
</html>`;
}

const inputPath = process.argv[2] || 'reports/latest-results.json';
const outputPath = process.argv[3] || 'reports/hush-evaluation-report.html';
const summaryJsonPath = outputPath.replace(/\.html$/i, '.summary.json');

if (!fs.existsSync(inputPath)) {
  console.error(`Input evaluation file not found: ${inputPath}`);
  process.exit(1);
}

const raw = JSON.parse(fs.readFileSync(inputPath, 'utf8'));
// Sanitize any absolute machine path embedded by Promptfoo before reporting
if (raw?.config?.metadata?.basePath) {
  raw.config.metadata.basePath = '.';
}
if (raw?.config?.basePath) {
  raw.config.basePath = '.';
}
if (raw?.basePath) {
  raw.basePath = '.';
}
const results = raw?.results?.results || raw?.results || [];

const grouped = new Map();
for (const r of results) {
  const label = shortPromptLabel(r.prompt?.label || r.promptId || 'default');
  if (!grouped.has(label)) grouped.set(label, []);
  grouped.get(label).push(r);
}

const prompts = [...grouped.entries()].map(([label, entries]) => computePromptMetrics(label, entries));

let comparison = null;
if (prompts.length >= 2) {
  const base = prompts[0];
  const cand = prompts[1];
  const improvements = [];
  const regressions = [];

  for (const [caseId, cInfo] of Object.entries(cand.byCaseId)) {
    const bInfo = base.byCaseId[caseId];
    if (!bInfo) continue;
    if (!bInfo.pass && cInfo.pass) {
      improvements.push({ caseId, group: cInfo.group, baseDecision: bInfo.actualDecision, candDecision: cInfo.actualDecision });
    } else if (bInfo.pass && !cInfo.pass) {
      regressions.push({ caseId, group: cInfo.group, reasons: cInfo.failureReasons });
    }
  }

  comparison = {
    baseline: base.label,
    candidate: cand.label,
    passRateDelta: cand.passRate - base.passRate,
    fprDelta: cand.falsePositiveRate - base.falsePositiveRate,
    fnrDelta: cand.falseNegativeRate - base.falseNegativeRate,
    latencyDeltaMs: cand.avgLatencyMs - base.avgLatencyMs,
    improvements,
    regressions
  };
}

const summary = {
  generatedAt: new Date().toISOString(),
  prompts,
  comparison
};

fs.mkdirSync(path.dirname(outputPath), { recursive: true });
fs.writeFileSync(outputPath, renderHtml(summary), 'utf8');
fs.writeFileSync(summaryJsonPath, JSON.stringify(summary, null, 2), 'utf8');

console.log(`Generated HTML report: ${outputPath}`);
console.log(`Generated JSON summary: ${summaryJsonPath}`);
for (const p of prompts) {
  console.log(`- ${p.label}: ${p.passed}/${p.total} (${pct(p.passRate)}), FPR=${pct(p.falsePositiveRate)}, FNR=${pct(p.falseNegativeRate)}, avgLatency=${p.avgLatencyMs.toFixed(0)}ms`);
}
