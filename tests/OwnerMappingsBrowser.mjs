import assert from 'node:assert/strict'
import { mkdtemp, readFile, rm, writeFile } from 'node:fs/promises'
import { tmpdir } from 'node:os'
import path from 'node:path'
import { fileURLToPath, pathToFileURL } from 'node:url'
import { createRequire } from 'node:module'
import { spawn } from 'node:child_process'
const frontend = fileURLToPath(new URL('../frontend/', import.meta.url))
const require = createRequire(path.join(frontend, 'package.json'))
const { createServer } = await import(pathToFileURL(require.resolve('vite')))
const profile = await mkdtemp(path.join(tmpdir(), 'sales-owners-test-'))
const server = await createServer({ root: frontend, configFile: path.join(frontend, 'vite.config.ts'), resolve: { alias: [
  { find: /^@hammer2fall\/identity-platform-react$/, replacement: path.join(frontend, 'tests/owners-mock.ts') },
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
  const base=`http://127.0.0.1:${server.httpServer.address().port}/tests/owners-smoke.html`

  await send('Emulation.setDeviceMetricsOverride',{width:1280,height:900,deviceScaleFactor:1,mobile:false})
  await send('Page.navigate',{url:base})
  await eventually(()=>evaluate(`document.querySelectorAll('.mapping-unmatched li').length===5`),'Overview lists missing')
  assert.equal(await evaluate(`document.querySelectorAll('input[type=email]').length`),0)
  assert.equal(await evaluate(`document.querySelectorAll('.mapping-columns')[0].getBoundingClientRect().bottom < document.querySelector('.mapping-existing').getBoundingClientRect().top + 2`),true,'Unmapped lists precede assignments')
  await click('Zuordnen')
  await eventually(()=>evaluate(`!!document.querySelector('dialog:modal')`),'Editor must be a modal')
  assert.equal(await evaluate(`document.querySelector('input[name="platform-person"]:checked').value`),'anna@example.test')
  assert.equal(await evaluate(`document.querySelector('dialog').textContent.includes('Mehrere passende Plattformbenutzer')`),true)
  await evaluate(`document.querySelector('input[value="crm-anna"]').click();document.querySelector('input[value="crm-bert"]').click()`)
  await click('Speichern')
  await eventually(()=>evaluate(`document.querySelectorAll('.mapping-existing tbody tr').length===2 && !document.querySelector('dialog')`),'Multiple assignments missing')
  await eventually(()=>evaluate(`document.querySelectorAll('.mapping-unmatched')[1].querySelectorAll('li').length===0`),'CRM gaps must update')
  await click('Neue Zuordnung')
  await evaluate(`document.querySelector('input[value="anna2@example.test"]').click()`)
  assert.equal(await evaluate(`document.querySelector('input[value="crm-anna"]').disabled && document.querySelector('input[value="crm-bert"]').disabled`),true,'Occupied CRM users must be disabled for other users')
  assert.equal(await evaluate(`document.querySelector('dialog').textContent.includes('Bereits zugeordnet an anna@example.test')`),true)
  await click('Schließen')
  await click('Bearbeiten')
  await evaluate(`document.querySelector('input[value="anna2@example.test"]').click()`)
  await click('Speichern')
  await eventually(()=>evaluate(`document.querySelector('.mapping-existing').textContent.includes('anna2@example.test') && !document.querySelector('dialog')`),'Editing must replace the user')
  assert.equal(await evaluate(`document.querySelectorAll('.mapping-existing tbody tr').length`),2,'Editing must not duplicate the old pair')
  await click('Löschen')
  await eventually(()=>evaluate(`document.querySelectorAll('.mapping-existing tbody tr').length===1`),'Delete missing')
  await eventually(()=>evaluate(`document.querySelectorAll('.mapping-unmatched')[1].querySelectorAll('li').length===1`),'Deleted CRM mapping must reappear as unassigned')
  await click('Neue Zuordnung')
  await evaluate(`document.querySelector('input[value="admin@example.test"]').click();document.querySelector('input[value="crm-bert"]').click()`)
  await click('Speichern')
  await eventually(()=>evaluate(`document.querySelectorAll('.mapping-existing tbody tr').length===2 && !document.querySelector('dialog')`),'Adding another platform user missing')
  assert.equal(await evaluate(`document.querySelector('.mapping-existing').getBoundingClientRect().bottom <= innerHeight`),true,'Overview must show all three sections at a glance')
  if (process.env.OWNER_MAPPING_SCREENSHOT) {
    const shot = await send('Page.captureScreenshot',{format:'png'})
    await writeFile(process.env.OWNER_MAPPING_SCREENSHOT, Buffer.from(shot.data,'base64'))
  }
  await send('Emulation.setDeviceMetricsOverride',{width:390,height:844,deviceScaleFactor:1,mobile:true})
  assert.equal(await evaluate(`document.documentElement.scrollWidth<=innerWidth`),true,'Overview must fit mobile')
  await click('Bearbeiten')
  assert.equal(await evaluate(`document.querySelector('dialog').getBoundingClientRect().width<=innerWidth`),true,'Editor must fit mobile')
  await click('Schließen')
  await send('Page.navigate',{url:base+'?failure'})
  await eventually(()=>evaluate(`document.body.textContent.includes('Vorschläge sind derzeit nicht verfügbar')`),'Suggestion error missing')
  await click('Neue Zuordnung')
  assert.equal(await evaluate(`document.querySelectorAll('input[name="platform-person"]').length`),3,'Directory selection works without suggestions')
  await click('Schließen')
  await send('Page.navigate',{url:base+'?conflicts'})
  await eventually(()=>evaluate(`document.querySelectorAll('.mapping-existing tbody tr').length===2 && document.body.textContent.includes('Konflikt: mehrfach zugeordnet')`),'Legacy conflicts must be visible and retained for deliberate resolution')
  await click('Löschen')
  await eventually(()=>evaluate(`document.querySelectorAll('.mapping-existing tbody tr').length===1 && !document.body.textContent.includes('Konflikt: mehrfach zugeordnet')`),'Deleting a duplicate must resolve the conflict')
  await send('Page.navigate',{url:base+'?reader'})
  await eventually(()=>evaluate(`document.body.textContent.includes('Keine Berechtigung')`),'Admin guard missing')
  assert.equal(await evaluate(`document.querySelectorAll('input,select').length`),0)
  assert.deepEqual(errors,[])
  console.log('Owner mapping browser: side-by-side overview, modal selection, suggestions, multiple assignments, edit, delete, unmatched lists, mobile and access passed.')

} finally {
  socket?.close(); if(chrome&&!chrome.killed) chrome.kill()
  await server.close()
  for(const p of pending.values()) clearTimeout(p.timer)
  await sleep(300)
  // Only the exact directory created by this test is removed.
  await rm(profile,{recursive:true,force:true,maxRetries:10,retryDelay:200})
}
