import assert from 'node:assert/strict'
import { mkdtemp, readFile, rm } from 'node:fs/promises'
import { tmpdir } from 'node:os'
import path from 'node:path'
import { fileURLToPath, pathToFileURL } from 'node:url'
import { createRequire } from 'node:module'
import { spawn } from 'node:child_process'
const frontend = fileURLToPath(new URL('../frontend/', import.meta.url))
const require = createRequire(path.join(frontend, 'package.json'))
const { createServer } = await import(pathToFileURL(require.resolve('vite')))
const profile = await mkdtemp(path.join(tmpdir(), 'sales-rules-test-'))
const server = await createServer({ root: frontend, configFile: path.join(frontend, 'vite.config.ts'), resolve: { alias: [
  { find: /^@hammer2fall\/identity-platform-react$/, replacement: path.join(frontend, 'tests/rules-mock.ts') },
] }, server: { host: '127.0.0.1', port: 0 } })
let chrome, socket, sequence = 0
const pending = new Map(), errors = []
const sleep = ms => new Promise(r => setTimeout(r, ms))
async function eventually(check, message) {
  for (let i=0; i<100; i++) { if (await check()) return; await sleep(100) }
  throw new Error(message)
}
try {
  await server.listen()
  chrome = spawn(process.env.REPORT_TEST_BROWSER ?? 'C:\\Program Files\\Google\\Chrome\\Application\\chrome.exe',
    ['--headless=new','--no-first-run','--no-default-browser-check','--disable-extensions','--remote-debugging-port=0',`--user-data-dir=${profile}`,'about:blank'], { stdio: 'ignore' })
  chrome.on('error', e => errors.push(e.message))
  let port
  await eventually(async () => { try { port=(await readFile(path.join(profile,'DevToolsActivePort'),'utf8')).split('\n')[0]; return true } catch { return false } },'Chrome did not start')
  const targets = await (await fetch(`http://127.0.0.1:${port}/json/list`)).json()
  socket = new WebSocket(targets.find(t => t.type==='page').webSocketDebuggerUrl)
  await new Promise((resolve,reject) => { socket.onopen=resolve; socket.onerror=reject })
  socket.onmessage = e => {
    const m=JSON.parse(e.data)
    if (pending.has(m.id)) { const p=pending.get(m.id); pending.delete(m.id); clearTimeout(p.timer); m.error?p.reject(new Error(m.error.message)):p.resolve(m.result) }
    if(m.method==='Runtime.exceptionThrown') errors.push(m.params.exceptionDetails.exception?.description ?? m.params.exceptionDetails.text)
  }
  const send=(method,params={})=>new Promise((resolve,reject)=>{
    const id=++sequence, timer=setTimeout(()=>{pending.delete(id);reject(new Error(method+' timed out'))},15000)
    pending.set(id,{resolve,reject,timer});socket.send(JSON.stringify({id,method,params}))
  })
  const evaluate=async expression=>{
    const result=await send('Runtime.evaluate',{expression,returnByValue:true,awaitPromise:true})
    if(result.exceptionDetails) throw new Error(result.exceptionDetails.text)
    return result.result.value
  }
  const click=async text=>eventually(()=>evaluate(`(()=>{const b=[...document.querySelectorAll('button')].find(b=>b.textContent.trim()===${JSON.stringify(text)}&&!b.disabled);if(!b)return false;b.click();return true})()`),'Button unavailable: '+text)
  const input=async (id,value)=>evaluate(`(()=>{const el=document.getElementById(${JSON.stringify(id)});Object.getOwnPropertyDescriptor(HTMLInputElement.prototype,'value').set.call(el,${JSON.stringify(value)});el.dispatchEvent(new Event('input',{bubbles:true}))})()`)
  await send('Runtime.enable'); await send('Page.enable')
  const base=`http://127.0.0.1:${server.httpServer.address().port}/tests/rules-smoke.html`
  await send('Page.navigate',{url:base})
  await eventually(()=>evaluate(`document.body.textContent.includes('Noch keine eigenen Regeln')`),'Empty state missing')
  await evaluate(`[...document.querySelectorAll('button')].find(b=>b.textContent==='Regel anlegen').focus()`)
  await click('Regel anlegen')
  await eventually(()=>evaluate(`!!document.querySelector('dialog:modal') && document.activeElement?.id==='rule-name'`),'Create must open a modal with name focus')
  await send('Input.dispatchKeyEvent',{type:'keyDown',key:'Escape',code:'Escape',windowsVirtualKeyCode:27})
  await send('Input.dispatchKeyEvent',{type:'keyUp',key:'Escape',code:'Escape',windowsVirtualKeyCode:27})
  await eventually(()=>evaluate(`!document.querySelector('dialog') && document.activeElement?.textContent==='Regel anlegen'`),'Escape must close and restore focus')
  await click('Regel anlegen')
  await input('rule-name','Bestandskunden nachfassen')
  assert.equal(await evaluate(`!!document.getElementById('rule-title') || !!document.getElementById('rule-category')`),false)
  assert.equal(await evaluate(`document.getElementById('rule-scope').value`),'customer')
  assert.equal(await evaluate(`document.getElementById('rule-source').value`),'customer')
  assert.equal(await evaluate(`[...document.querySelectorAll('button')].find(b=>b.textContent==='Vorschau prüfen').disabled`),true)
  await click('UND-Bedingung hinzufügen')
  assert.equal(await evaluate(`document.querySelectorAll('.task-rule-condition').length`),2)
  await evaluate(`(()=>{const el=document.querySelector('[aria-label="Gruppe 1, Bedingung 2: Datenquelle"]');el.value='deal';el.dispatchEvent(new Event('change',{bubbles:true}))})()`)
  await evaluate(`(()=>{const el=document.querySelector('[aria-label="Gruppe 1, Bedingung 2: Feld"]');el.value='pipeline';el.dispatchEvent(new Event('change',{bubbles:true}))})()`)
  assert.equal(await evaluate(`document.querySelector('[aria-label="Gruppe 1, Bedingung 2: Wert"] option[value="pipeline-1"]').textContent`),'Bestandskunden')
  assert.equal(await evaluate(`document.getElementById('rule-source').value`),'customer')
  await evaluate(`document.querySelector('[aria-label="Gruppe 1, Bedingung 2 entfernen"]').click()`)
  await click('ODER-Gruppe hinzufügen')
  assert.equal(await evaluate(`document.querySelectorAll('.task-rule-group').length`),2)
  await evaluate(`[...document.querySelectorAll('.task-rule-group')][1].querySelectorAll('button')[2].click()`)
  await click('Entwurf speichern')
  await eventually(()=>evaluate(`document.body.textContent.includes('Als inaktiver Entwurf gespeichert')`),'Draft not saved')
  await click('Vorschau prüfen')
  await eventually(()=>evaluate(`document.body.textContent.includes('Beispielkunde')`),'Preview missing')
  assert.match(await evaluate(`document.querySelector('.task-rule-preview').textContent`),/Erfüllt Gruppe 1 vollständig/)
  assert.equal(await evaluate(`[...document.querySelectorAll('button')].find(b=>b.textContent==='Regel aktivieren').disabled`),true)
  await evaluate(`document.querySelector('.task-rule-confirm input').click()`)
  await click('Regel aktivieren')
  await eventually(()=>evaluate(`document.body.textContent.includes('Regel aktiviert.')`),'Activation failed')
  await click('Regel deaktivieren')
  await eventually(()=>evaluate(`document.body.textContent.includes('Regel deaktiviert.')`),'Deactivation failed')
  await click('Vorschau prüfen')
  await eventually(()=>evaluate(`!!document.querySelector('.task-rule-preview')`),'Second preview missing')
  await input('rule-name','Geänderte Regel')
  assert.equal(await evaluate(`!!document.querySelector('.task-rule-preview')`),false)
  await click('Entwurf speichern')
  await eventually(()=>evaluate(`document.body.textContent.includes('Als inaktiver Entwurf gespeichert')`),'Edited draft not saved')
  await send('Emulation.setDeviceMetricsOverride',{width:390,height:844,deviceScaleFactor:1,mobile:true})
  assert.equal(await evaluate(`document.documentElement.scrollWidth <= window.innerWidth`),true)
  await send('Page.navigate',{url:base+'?defaults'})
  await eventually(()=>evaluate(`document.body.textContent.includes('Rest / Akquise (1)')`),'Scope counts missing')
  await click('Rest / Akquise (1)')
  await eventually(()=>evaluate(`document.body.textContent.includes('Standardregel · DEFAULT-FOLLOW-UP')`),'Default identification missing')
  assert.match(await evaluate(`document.querySelector('.teams-table').textContent`), /Bestehende Folgeschritte ohne Freigabe/)
  for (const width of [1440, 390]) {
    await send('Emulation.setDeviceMetricsOverride',{width,height:900,deviceScaleFactor:1,mobile:width===390})
    assert.equal(await evaluate(`document.documentElement.scrollWidth <= window.innerWidth`),true, 'Long descriptions must not widen the page')
    assert.equal(await evaluate(`[...document.querySelectorAll('button')].filter(b=>['Regel anlegen','Bearbeiten'].includes(b.textContent)).every(b=>{const r=b.getBoundingClientRect();return r.left>=0&&r.right<=innerWidth})`),true, 'Create and edit must be reachable without horizontal scrolling')
  }
  await click('Bearbeiten')
  await eventually(()=>evaluate(`!!document.querySelector('dialog:modal') && document.querySelector('#rule-editor-title')?.textContent==='Regel bearbeiten'`),'Edit must open in a modal')
  assert.equal(await evaluate(`(()=>{const r=document.querySelector('dialog').getBoundingClientRect();return r.left>=0&&r.right<=innerWidth&&r.top>=0&&r.bottom<=innerHeight})()`),true,'Mobile modal must fit the viewport')
  assert.equal(await evaluate(`document.getElementById('rule-source').value`),'work-item')
  assert.equal(await evaluate(`document.querySelector('[aria-label="Gruppe 1, Bedingung 1: Wert"]').value`),'true')
  assert.equal(await evaluate(`document.getElementById('rule-description').value.startsWith('Bestehende Folgeschritte ohne Freigabe zuordnen.')`),true)
  await click('Vorschau prüfen')
  await eventually(()=>evaluate(`document.body.textContent.includes('verfügbare Zuordnungskandidaten')`),'Assignment preview wording missing')
  assert.equal(await evaluate(`document.getElementById('rule-source').disabled`),false)
  await evaluate(`(()=>{const el=document.getElementById('rule-source');el.value='lead';el.dispatchEvent(new Event('change',{bubbles:true}))})()`)
  assert.equal(await evaluate(`document.querySelectorAll('.task-rule-condition').length`),1)
  assert.equal(await evaluate(`!!document.querySelector('.task-rule-preview')`),false)
  await click('Entwurf speichern')
  await eventually(()=>evaluate(`document.querySelector('dialog')?.textContent.includes('Als inaktiver Entwurf gespeichert')`),'Changed source must save as a draft')
  assert.equal(await evaluate(`document.getElementById('rule-source').value`),'lead')
  assert.equal(await evaluate(`document.querySelector('#rule-source option[value="work-item"]').disabled`),false)
  await send('Page.navigate',{url:base+'?reader'})
  await eventually(()=>evaluate(`document.body.textContent.includes('von der Mandantenadministration verwaltet')`),'Reader access guard missing')
  assert.equal(await evaluate(`document.querySelectorAll('button').length`),0)
  await send('Page.navigate',{url:base+'?failure'})
  await eventually(()=>evaluate(`!!document.querySelector('[role=alert]')`),'Load error missing')
  assert.deepEqual(errors,[])
  console.log('Task rules browser: rule editor, AND/OR, draft, preview reasons, confirmation, activation, deactivation, dirty-state reset, mobile and read access passed.')
} finally {
  socket?.close(); if(chrome&&!chrome.killed) chrome.kill()
  await server.close()
  for(const p of pending.values()) clearTimeout(p.timer)
  await sleep(300)
  // Only the exact directory created by this test is removed.
  await rm(profile,{recursive:true,force:true,maxRetries:10,retryDelay:200})
}
