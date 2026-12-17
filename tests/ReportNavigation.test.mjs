import test from 'node:test'
import assert from 'node:assert/strict'
import { readFileSync } from 'node:fs'
import { fileURLToPath } from 'node:url'
import { createRequire, Module } from 'node:module'
import path from 'node:path'

const frontend = fileURLToPath(new URL('../frontend/', import.meta.url))
const require = createRequire(path.join(frontend, 'package.json'))
const ts = require('typescript')
const React = require('react')
const { renderToStaticMarkup } = require('react-dom/server')
function load(name, overrides = {}) {
  const filename = path.join(frontend, 'src', name)
  const compiled = ts.transpileModule(readFileSync(filename, 'utf8'), {
    compilerOptions: { module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX, target: ts.ScriptTarget.ES2022 },
  }).outputText
  const module = new Module(filename)
  module.filename = filename
  module.paths = Module._nodeModulePaths(frontend)
  module.require = id => Object.hasOwn(overrides, id) ? overrides[id] : require(id)
  module._compile(compiled, filename)
  return module.exports
}
const navigation = load('salesNavigation.ts')
const evidence = load('ReportEvidence.tsx')

test('four work themes cover all existing rules once; reports stay under Steuerung', () => {
  assert.deepEqual(navigation.workThemes.map(t => t.title), ['Auslaufende Produkte', 'Schlummernde Leads', 'Wiedervorlagen', 'Meeting Report'])
  const rules = navigation.workThemes.flatMap(t => t.rules).sort()
  assert.deepEqual(rules, Array.from({ length: 18 }, (_, i) => `R-${String(i + 1).padStart(2, '0')}`))
  assert.equal(navigation.themeForRule('R-06'), 'renewals')
  assert.equal(navigation.themeForRule(null), 'other')
  assert.equal(navigation.themeForRule('future-rule'), 'other')
  assert.ok(!navigation.reportSections.some(s => s.reports.includes('meetings')))
  assert.equal(navigation.reportSections.find(s => s.key === 'month').timeframe, 'month')
  assert.equal(navigation.reportSections.find(s => s.key === 'year').timeframe, 'year')
  assert.equal(navigation.reportSections.find(s => s.key === 'lifetime').timeframe, 'lifetime')
  const grouped = navigation.workRuleGroups.flatMap(group => group.rules)
  assert.deepEqual([...grouped].sort(), [...navigation.workThemes.find(theme => theme.key === 'followups').rules].sort())
  assert.equal(new Set(grouped).size, grouped.length)
})

test('top-level routes start with personal workspace and old sales links remain available', () => {
  globalThis.window = { location: { origin: 'https://sales.example' } }
  for (const root of ['/', '/tenant-id']) {
    const routes = load('salesRoutes.tsx', { './identityPlatformConfig': { tenantApplicationPath: { routerBasePath: root } } })
    assert.deepEqual(routes.salesRoutes.slice(0, 8).map(r => r.title), ['Mein Tag', 'Meine Woche', 'Teamwoche', 'Meine Kunden', 'Meine Zahlen', 'Meine Aufgaben', 'Arbeit', 'Steuerung'])
    assert.equal(routes.resolveSalesRoute(root), 'my-day')
    const base = root === '/' ? '' : root
    assert.equal(routes.canonicalSalesEntryPath(root), `${base}/my-day`)
    assert.equal(routes.resolveSalesRoute(`${base}/my-day`), 'my-day')
    assert.equal(routes.resolveSalesRoute(`${base}/my-week`), 'my-week')
    assert.equal(routes.salesRoutes.find(route => route.id === 'team-week').route, `${base}/team-week`)
    assert.equal(routes.resolveSalesRoute(`${base}/team-week/`), 'team-week')
    assert.equal(routes.resolveSalesRoute(`${base}/my-week/team`), 'team-week')
    assert.equal(routes.canonicalSalesEntryPath(`${base}/my-week/team/`), `${base}/team-week`)
    assert.equal(routes.resolveSalesRoute(`${base}/my-customers`), 'my-customers')
    assert.equal(routes.resolveSalesRoute(`${base}/my-customers/leads`), 'my-customers')
    assert.equal(routes.resolveSalesRoute(`${base}/my-numbers`), 'my-numbers')
    assert.equal(routes.resolveSalesRoute(`${base}/my-tasks`), 'my-tasks')
    assert.equal(routes.canonicalSalesEntryPath(`${base}/auth/callback`), `${base}/auth/callback`)
    assert.equal(routes.canonicalSalesEntryPath(`${base}/reports`), `${base}/reports`)
    for (const [route, expected] of [['worklist', 'worklist'], ['reports', 'dashboard'], ['teams', 'teams'], ['task-goal-profiles', 'task-goal-profiles'], ['settings/dashboard', 'dashboard-layout'], ['import', 'import'], ['usage', 'usage']]) {
      assert.equal(routes.resolveSalesRoute(`${base}/${route}/`), expected)
    }
    const tabs = load('DashboardNavigation.tsx', { './salesRoutes': routes, './salesNavigation': navigation })
    assert.equal(tabs.dashboardSectionUrl('worklist', 'followups'), `${base}/worklist?section=followups`)
    assert.equal(tabs.dashboardSectionUrl('reports', 'month'), `${base}/reports?section=month`)
    const html = renderToStaticMarkup(React.createElement(tabs.DashboardNavigation, { area: 'worklist', activeKey: 'followups' }))
    assert.equal((html.match(/aria-current="page"/g) ?? []).length, 1)
    assert.match(html, /aria-current="page">Wiedervorlagen/)
    assert.equal((html.match(/<a /g) ?? []).length, 11)
  }
})

test('report selection preserves layout/text, permissions and original saved tree', () => {
  const node = (id, type, props = {}) => ({ id, type, title: id, text: null, reportKey: null, columns: 6, gridColumns: 12, visible: true, allowed: true, children: [], ...props })
  const tree = [node('heading', 'heading'), node('tabs', 'tabs', { children: [node('cockpit', 'report', { reportKey: 'cockpit' }), node('meetings', 'report', { reportKey: 'meetings' })] }), node('secret', 'grid', { allowed: false, children: [node('hidden', 'report', { reportKey: 'cockpit' })] })]
  const before = JSON.stringify(tree)
  const result = navigation.filterReportLayout(tree, ['cockpit'])
  assert.equal(result.length, 2)
  assert.equal(result[0].type, 'heading')
  assert.deepEqual(result[1].children.map(n => n.id), ['cockpit'])
  assert.equal(JSON.stringify(tree), before)
  assert.deepEqual(navigation.filterReportLayout(tree, ['absent']), [])
  tree[1].visible = false
  assert.deepEqual(navigation.filterReportLayout(tree, ['cockpit']), [])
})

const metric = { key: 'won', label: 'Gewonnener Umsatz', value: 27, unit: 'money', currency: 'EUR', period: 'September 2026', source: 'CRM → synchronisierte Deals', calculation: 'Summe gewonnener Deals', unavailableReason: null, recordKeys: Array.from({ length: 27 }, (_, i) => `deal:${i}`) }
const snapshot = { metrics: { won: metric }, records: Object.fromEntries(metric.recordKeys.map((key, i) => [key, { key, kind: 'deal', name: `Datensatz-${String(i).padStart(2, '0')}`, customer: null, owner: 'Test', status: 'won', date: null, amount: 1, currency: 'EUR', detail: '<script>unsafe</script>', externalUrl: i === 0 ? 'javascript:alert(1)' : 'https://crm.example/record' }])) }
const render = child => renderToStaticMarkup(React.createElement(evidence.ReportEvidenceProvider, { evidence: snapshot, generatedAt: '2026-09-19T12:00:00Z' }, child))
test('KPI uses accessible button and exposes period, source and calculation', () => {
  const html = render(React.createElement(evidence.MetricTile, { metricKey: 'won' }))
  assert.match(html, /<button/)
  assert.match(html, /aria-label="Gewonnener Umsatz: 27 EUR. Datensätze anzeigen"/)
  assert.match(html, /September 2026/)
  assert.match(html, /Quelle &amp; Berechnung/)
  assert.match(html, /Summe gewonnener Deals/)
  assert.match(html, /<dialog[^>]*aria-labelledby="report-detail-title"/)
  assert.equal(evidence.metricValue({ ...metric, value: null }), 'Nicht berechenbar')
  assert.equal(evidence.metricValue({ ...metric, value: 0 }), '0 EUR')
})
test('details paginate all records, escape text and sanitize CRM links', () => {
  const html = render(React.createElement(evidence.EvidenceTable, { metricKey: 'won' }))
  assert.match(html, /27 von 27 Datensätzen · Seite 1 von 2/)
  assert.match(html, /Datensatz-24/)
  assert.doesNotMatch(html, /Datensatz-25|javascript:|<script>/)
  assert.match(html, /&lt;script&gt;unsafe/)
  assert.match(html, /type="search"/)
  assert.match(html, /Weiter/)
  assert.equal(evidence.safeCrmUrl('/relative'), null)
  assert.equal(evidence.safeCrmUrl('data:text/html,test'), null)
})
test('chart bars are keyboard-activatable drilldown buttons and support owner labels', () => {
  const html = render(React.createElement(evidence.EvidenceChart, { prefix: 'wo', suffix: 'n', labels: { won: 'Vertrieb' } }))
  assert.match(html, /<button[^>]*class="chart-detail-button"/)
  assert.match(html, /aria-label="Vertrieb: 27 EUR. Datensätze anzeigen"/)
  assert.match(html, /width:100%/)
})

test('pie shares, legend and accessible segments use the same metric values', () => {
  const shareSnapshot = { metrics: {
    'share:a': { ...metric, key: 'share:a', label: 'Branche A', value: 40 },
    'share:b': { ...metric, key: 'share:b', label: 'Branche B', value: 60 },
    'share:zero': { ...metric, key: 'share:zero', label: 'Ohne Umsatz', value: 0 },
  }, records: snapshot.records }
  const html = renderToStaticMarkup(React.createElement(evidence.ReportEvidenceProvider, { evidence: shareSnapshot, generatedAt: '2026-10-09' },
    React.createElement(evidence.EvidenceChart, { prefix: 'share:', variant: 'pie', title: 'Umsatz nach Branche' })))
  assert.match(html, /Kuchendiagramm: Umsatz nach Branche/)
  assert.equal((html.match(/class="pie-segment"/g) ?? []).length, 2)
  assert.equal((html.match(/class="chart-detail-button pie-legend-button"/g) ?? []).length, 3)
  assert.match(html, /Branche A: 40 EUR, 40 %. Datensätze anzeigen/)
  assert.match(html, /Branche B: 60 EUR, 60 %. Datensätze anzeigen/)
  assert.match(html, /role="button" tabindex="0"/)
  assert.doesNotMatch(html, /NaN|Infinity/)
})

test('a single positive slice renders a full circle and other groups stay in the legend', () => {
  const data = { metrics: { 'share:only': { ...metric, key: 'share:only', value: 10 }, 'share:other': { ...metric, key: 'share:other', label: 'Sonstige', value: 0 } }, records: snapshot.records }
  const html = renderToStaticMarkup(React.createElement(evidence.ReportEvidenceProvider, { evidence: data, generatedAt: '2026-10-09' },
    React.createElement(evidence.EvidenceChart, { prefix: 'share:', variant: 'pie' })))
  assert.match(html, /<circle/)
  assert.doesNotMatch(html, /<path/)
  assert.match(html, /100 %/)
  assert.match(html, /Sonstige: 0 EUR/)
})

test('pie charts never invent shares for zero, missing, negative or mixed-currency values', () => {
  for (const [values, currencies, message] of [
    [[0, 0], ['EUR', 'EUR'], 'Alle Werte sind 0'],
    [[null, 40], ['EUR', 'EUR'], 'Nicht alle Werte sind berechenbar'],
    [[-10, 40], ['EUR', 'EUR'], 'Negative Werte'],
    [[10, 40], ['EUR', 'USD'], 'Unterschiedliche Währungen'],
  ]) {
    const data = { metrics: Object.fromEntries(values.map((value, i) => ['share:' + i,
      { ...metric, key: 'share:' + i, value, currency: currencies[i] }])), records: snapshot.records }
    const html = renderToStaticMarkup(React.createElement(evidence.ReportEvidenceProvider, { evidence: data, generatedAt: '2026-10-09' },
      React.createElement(evidence.EvidenceChart, { prefix: 'share:', variant: 'pie' })))
    assert.ok(html.includes(message))
    assert.doesNotMatch(html, /<svg|pie-percentage|NaN|Infinity/)
    assert.equal((html.match(/class="chart-detail-button pie-legend-button"/g) ?? []).length, 2)
  }
})

const supplementary = load('SpecifiedReports.tsx', { './ReportEvidence': evidence })
function renderSupplementary(values, kind = 'stacked') {
  const metrics = Object.fromEntries(values.map((value, index) => ['metric-' + index, {
    key: 'metric-' + index, label: 'Series ' + index, value: value.value, unit: value.unit ?? 'money',
    currency: value.currency ?? 'EUR', period: 'Synthetic year', source: 'Synthetic', calculation: 'Fixture',
    unavailableReason: value.value === null ? 'Source missing' : null, recordKeys: [],
  }]))
  return renderToStaticMarkup(React.createElement(evidence.ReportEvidenceProvider, {
    evidence: { metrics, records: {}, panels: [{key:'test',area:'test',title:'Test',kind,description:'',columns:values.map((_,i)=>'Series '+i),rows:[{label:'2026',metricKeys:Object.keys(metrics)}]}] },
    generatedAt:'2026-10-09T12:00:00Z',
  }, React.createElement(supplementary.SupplementaryReports, {area:'test'})))
}
test('supplementary charts preserve unavailable, negative and mixed-currency values in details', () => {
  const unavailable=renderSupplementary([{value:null}], 'area')
  assert.match(unavailable,/fehlen berechenbare Werte/)
  assert.doesNotMatch(unavailable,/report-series-svg/)
  const negative=renderSupplementary([{value:-5},{value:10}])
  assert.match(negative,/Negative Werte/)
  assert.doesNotMatch(negative,/report-stacked-track/)
  const mixed=renderSupplementary([{value:10,unit:'calculated-money',currency:'EUR'},{value:20,unit:'calculated-money',currency:'USD'}],'line')
  assert.match(mixed,/Unterschiedliche Währungen/)
  assert.doesNotMatch(mixed,/report-series-svg/)
  assert.match(mixed,/10 EUR/)
  assert.match(mixed,/20 USD/)
})
