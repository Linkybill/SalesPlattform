
export const resolveTenantApplicationPath = (_: string, url: string) => ({ applicationRootUrl: url, applicationBaseUrl: url })
const drafts = [
 {question:'Bestandskunden nach vier Wochen kontaktieren',expired:false,change:{draftId:'active',title:'Bestandskunden kontaktieren',details:['Letzter Kontakt älter als 28 Tage'],approval:'synthetic-approval'}},
 {question:'Verträge prüfen',expired:true,change:{draftId:'expired',title:'Verträge',details:['Vertragsende in 90 Tagen'],approval:null}}
]
const requests: string[] = []
const context = {activeTenantId:'synthetic-tenant', getAccessToken:async()=> 'synthetic-token',
 authorizedFetch:async(url:string,init?:RequestInit)=>{
  requests.push((init?.method ?? 'GET')+' '+url)
  if(init?.method==='DELETE') { const i=drafts.findIndex(d=>url.endsWith('/'+d.change.draftId));if(i>=0)drafts.splice(i,1);return new Response(null,{status:204}) }
  if(init?.method==='POST') {drafts.splice(0,1);return Response.json({message:'Gespeichert'})}
  return Response.json(drafts)
 }}
Object.assign(window,{testRequests:requests})
export const useApplicationContext=()=>context
