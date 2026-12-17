import assert from 'node:assert/strict'
import { mkdir, mkdtemp, readFile, rm, writeFile } from 'node:fs/promises'
import { tmpdir } from 'node:os'
import path from 'node:path'
import { fileURLToPath, pathToFileURL } from 'node:url'
import { createRequire } from 'node:module'
import { spawn } from 'node:child_process'

const frontend = fileURLToPath(new URL('../frontend/', import.meta.url))
const evidence = process.env.PERSONAL_SALES_EVIDENCE_DIR ?? path.resolve(frontend, '../docs/ki/belege/personal-sales-workspace-2026-12-13')
process.env.VITE_PLATFORM_API_BASE_URL ??= 'https://sales.test/platform'
process.env.VITE_TENANT_PORTAL_URL ??= 'https://sales.test/tenant'
const require = createRequire(path.join(frontend, 'package.json'))
const { createServer } = await import(pathToFileURL(require.resolve('vite')))
const profile = await mkdtemp(path.join(tmpdir(), 'personal-sales-workspace-'))
const server = await createServer({ root: frontend, configFile: path.join(frontend, 'vite.config.ts'), resolve: { alias: [
  { find: /^@hammer2fall\/identity-platform-react$/, replacement: path.join(frontend, 'tests/personal-sales-mock.ts') },
] }, server: { host: '127.0.0.1', port: 0 } })
let chrome, socket, sequence = 0
const pending = new Map(), errors = []
const sleep = ms => new Promise(resolve => setTimeout(resolve, ms))
async function eventually(check, message) { for (let i=0;i<100;i++){if(await check())return;await sleep(100)} throw new Error(message) }
try {
  await server.listen()
  chrome = spawn(process.env.REPORT_TEST_BROWSER ?? 'C:\\Program Files\\Google\\Chrome\\Application\\chrome.exe',
    ['--headless=new','--no-first-run','--no-default-browser-check','--disable-extensions','--remote-debugging-port=0',`--user-data-dir=${profile}`,'about:blank'],{stdio:'ignore'})
  let port
  await eventually(async()=>{try{port=(await readFile(path.join(profile,'DevToolsActivePort'),'utf8')).split(/\r?\n/)[0];return true}catch{return false}},'Chrome did not start')
  const targets=await(await fetch(`http://127.0.0.1:${port}/json/list`)).json()
  socket=new WebSocket(targets.find(t=>t.type==='page').webSocketDebuggerUrl)
  await new Promise((resolve,reject)=>{socket.onopen=resolve;socket.onerror=reject})
  socket.onmessage=e=>{const m=JSON.parse(e.data);if(pending.has(m.id)){const p=pending.get(m.id);pending.delete(m.id);clearTimeout(p.timer);m.error?p.reject(Error(m.error.message)):p.resolve(m.result)}if(m.method==='Runtime.exceptionThrown')errors.push(m.params.exceptionDetails.exception?.description??m.params.exceptionDetails.text)}
  const send=(method,params={})=>new Promise((resolve,reject)=>{const id=++sequence,timer=setTimeout(()=>{pending.delete(id);reject(Error(`${method} timed out`))},15000);pending.set(id,{resolve,reject,timer});socket.send(JSON.stringify({id,method,params}))})
  const evaluate=async expression=>{const result=await send('Runtime.evaluate',{expression,returnByValue:true,awaitPromise:true});if(result.exceptionDetails)throw Error(result.exceptionDetails.text);return result.result.value}
  const click=async selector=>eventually(()=>evaluate(`(()=>{const e=document.querySelector(${JSON.stringify(selector)});if(!e||e.disabled)return false;e.click();return true})()`),`Element unavailable: ${selector}`)
  const clickLabel=async(selector,label)=>eventually(()=>evaluate(`(()=>{const e=[...document.querySelectorAll(${JSON.stringify(selector)})].find(x=>x.textContent.trim().startsWith(${JSON.stringify(label)}));if(!e||e.disabled)return false;e.click();return true})()`),`Element unavailable: ${label}`)
  const assertPersonalTabs = async current => {
    const tabs = await evaluate(`Array.from(document.querySelectorAll('.personal-top-tabs a'), link => ({
      label: link.textContent, current: link.getAttribute('aria-current') === 'page',
    }))`)
    assert.deepEqual(tabs.map(tab => tab.label), ['Mein Tag', 'Meine Woche', 'Teamwoche', 'Meine Kunden', 'Meine Zahlen'])
    assert.deepEqual(tabs.filter(tab => tab.current).map(tab => tab.label), [current])
  }
  const screenshot=async name=>{const captured=await send('Page.captureScreenshot',{format:'png',captureBeyondViewport:false});await writeFile(path.join(evidence,`${name}.png`),Buffer.from(captured.data,'base64'))}
  await send('Runtime.enable');await send('Page.enable')
  await send('Emulation.setDeviceMetricsOverride',{width:1440,height:1000,deviceScaleFactor:1,mobile:false})
  await mkdir(evidence,{recursive:true})
  const base=`http://127.0.0.1:${server.httpServer.address().port}/tests/personal-sales-smoke.html`
  await send('Page.navigate',{url:base})
  await eventually(()=>evaluate(`document.querySelector('h1')?.textContent==='Mein Tag'`),'Personal day did not load')
  await assertPersonalTabs('Mein Tag')
  assert.equal(await evaluate(`document.querySelector('.personal-progress')?.textContent.includes('0 von 1 erledigt')`),true)
  assert.equal(await evaluate(`document.body.textContent.includes('Lead qualifizieren')`),true)
  await screenshot('01-mein-tag')
  await send('Emulation.setDeviceMetricsOverride', { width: 320, height: 900, deviceScaleFactor: 1, mobile: true })
  assert.equal(await evaluate(`(() => {
    const tabs = document.querySelector('.personal-top-tabs')
    const teamTab = tabs.querySelector('a[href="/team-week"]')
    return teamTab?.textContent === 'Teamwoche' && teamTab.getBoundingClientRect().right <= tabs.getBoundingClientRect().right
  })()`), true, 'Team week should be visible in the day navigation at 320px')
  await click('.personal-top-tabs a[href="/team-week"]')
  await eventually(() => evaluate(`location.pathname === '/team-week' && document.querySelector('.sales-week-agenda')?.textContent.includes('Vertretungsanruf')`), 'Team week did not open directly from the day')
  await assertPersonalTabs('Teamwoche')
  await evaluate('history.back()')
  await eventually(() => evaluate(`document.querySelector('.personal-progress')?.textContent.includes('0 von 1 erledigt')`), 'Browser back did not return to the day')
  await send('Emulation.setDeviceMetricsOverride', { width: 1440, height: 1000, deviceScaleFactor: 1, mobile: false })
  await clickLabel('.personal-groups>button','Neukunden')
  await eventually(()=>evaluate(`document.querySelector('.personal-subgroups')?.textContent.includes('Lead qualifizieren')`),'New-customer task group did not expand')
  await screenshot('02-neukunden-gruppe')
  await clickLabel('.personal-groups>button','Alles heute')
  await click('.personal-task-card .secondary-button:nth-of-type(3)')
  await eventually(()=>evaluate(`window.personalSalesRequests?.some(x=>x.url==='/api/me/day/assignment-1/snooze')`),'Tomorrow action was not saved')
  await click('.personal-task-card .primary-button')
  const textarea=await evaluate(`(()=>{const e=document.querySelector('textarea');Object.getOwnPropertyDescriptor(HTMLTextAreaElement.prototype,'value').set.call(e,'Lead besprochen.');e.dispatchEvent(new Event('input',{bubbles:true}));return true})()`)
  assert.equal(textarea,true)
  await click('.personal-comment button.primary-button')
  await eventually(()=>evaluate(`document.querySelector('.personal-progress')?.textContent.includes('1 von 1 erledigt')`),'Day progress did not update')
  assert.equal(await evaluate(`window.personalSalesRequests.some(x=>x.body?.text==='Lead besprochen.')`),true)
  assert.equal(await evaluate(`Array.from(document.querySelectorAll('.personal-groups > button')).find(e=>e.textContent.trim().startsWith('Neukunden'))?.textContent.includes('1')`),true)

  await click('a[href="/my-customers"]')
  await eventually(()=>evaluate(`document.querySelector('.personal-table tbody tr')?.textContent.includes('Kunde 01')`),'Customer list did not load')
  assert.equal(await evaluate(`document.querySelector('.personal-table tbody').children.length`),50)
  await click('.personal-table tbody tr button')
  await eventually(()=>evaluate(`document.querySelector('.personal-record')?.textContent.includes('Kundenkontakt')`),'Customer history did not load')
  assert.equal(await evaluate(`document.querySelector('.personal-record')?.textContent.includes('Angebot 2026-118')`),true)
  await screenshot('03-meine-kunden')
  await click('.personal-pagination button:last-child')
  await eventually(()=>evaluate(`document.querySelector('.personal-table tbody tr')?.textContent.includes('Kunde 51')`),'Customer pagination failed')
  await click('a[href="/my-customers/leads"]')
  await eventually(()=>evaluate(`document.querySelector('.personal-table tbody tr')?.textContent.includes('Design Büro')`),'Lead view did not load')
  assert.equal(await evaluate(`document.querySelector('.personal-table tbody').children.length`),1)
  await click('a[href="/my-numbers"]')
  await eventually(()=>evaluate(`document.querySelector('h1')?.textContent==='Meine Zahlen'`),'Personal metrics did not load')
  assert.equal(await evaluate(`document.body.textContent.includes('84')&&document.body.textContent.includes('31')&&document.body.textContent.includes('3 von 6 Abschlüssen')`),true)
  await screenshot('04-meine-zahlen')
  for(const width of [1440,390]){await send('Emulation.setDeviceMetricsOverride',{width,height:900,deviceScaleFactor:1,mobile:width===390});assert.equal(await evaluate('document.documentElement.scrollWidth<=window.innerWidth'),true,`Viewport ${width}px overflows`)}

  await click('a[href="/my-week"]')
  await eventually(() => evaluate(`document.querySelector('.sales-week-agenda')?.textContent.includes('Produktdemo')`), 'Personal week did not load')
  await assertPersonalTabs('Meine Woche')
  assert.deepEqual(await evaluate(`Array.from(document.querySelectorAll('.sales-week-kind')).map(x => x.textContent).sort()`), ['Anruf', 'Aufgabe', 'Termin'])
  assert.equal(await evaluate(`document.querySelector('a[aria-label="Produktdemo im CRM öffnen"]').href`), 'https://crm.example.test/events/1')
  assert.equal(await evaluate(`document.querySelector('[datetime="2026-12-17T09:00:00Z"]').textContent`), '10:00')
  await clickLabel('.sales-week-filters button', 'Anrufe')
  assert.deepEqual(await evaluate(`Array.from(document.querySelectorAll('.sales-week-entry-title strong')).map(x => x.textContent)`), ['Rückruf Studio'])
  await click('a[href="/team-week"]')
  await eventually(() => evaluate(`document.querySelector('.sales-week-agenda')?.textContent.includes('Vertretungsanruf')`), 'Team week did not load')
  assert.equal(await evaluate(`document.querySelector('.sales-week-agenda').textContent.includes('kollegin@example.test')`), true)
  const select = (index, value) => evaluate(`(() => { const el = document.querySelectorAll('.sales-week-team-tools select')[${index}]; el.value = ${JSON.stringify(value)}; el.dispatchEvent(new Event('change', { bubbles: true })); })()`)
  await select(1, 'colleague')
  assert.deepEqual(await evaluate(`Array.from(document.querySelectorAll('.sales-week-entry-title strong')).map(x => x.textContent)`), ['Vertretungsanruf'])
  assert.equal(await evaluate('document.documentElement.scrollWidth <= window.innerWidth'), true, 'Team week should fit mobile')
  await select(0, 'south')
  await eventually(() => evaluate(`document.querySelector('.sales-week-message')?.textContent.includes('Keine Einträge')`), 'Empty team week did not show an empty state')
  assert.equal(await evaluate(`window.personalSalesRequests.some(x => x.url === '/api/me/team-week?teamId=south')`), true)
  await evaluate('history.back()')
  await eventually(() => evaluate(`document.querySelector('h1')?.textContent === 'Meine Woche'`), 'Browser back did not return to the personal week')
  await click('.personal-top-tabs a[href="/my-customers"]')
  await eventually(() => evaluate(`document.querySelector('h1')?.textContent === 'Meine Kunden'`), 'Customers did not open directly from the personal week')
  await assertPersonalTabs('Meine Kunden')
  assert.deepEqual(errors,[])
  console.log('Personal workspace browser passed for task actions, customer and lead separation, metrics, personal and team weeks, and mobile layout.')
} finally {
  socket?.close();if(chrome&&!chrome.killed)chrome.kill();await server.close();for(const p of pending.values())clearTimeout(p.timer);await sleep(250)
  await rm(profile,{recursive:true,force:true,maxRetries:10,retryDelay:200})
}
