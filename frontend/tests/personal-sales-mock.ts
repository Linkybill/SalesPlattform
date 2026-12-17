export const resolveTenantApplicationPath = () => ({ routerBasePath: '', applicationRootUrl: 'https://sales.test', applicationBaseUrl: 'https://sales.test' })
const task = { id: 'assignment-1', ruleCode: 'MIG-R-09-lead-acquisition', taskType: 'lead', targetType: 'lead', targetId: 'lead-1', title: 'Lead qualifizieren', targetName: 'Design Büro', customerName: null, phone: '+492211234567', email: 'lead@example.test', ownerName: 'A', assignedOn: '2026-12-13', dueAt: '2026-12-13T10:00:00+01:00', description: 'Inbound-Anfrage', status: 'open', crmUrl: 'https://crm.example.test/leads/1', crmTaskUrl: null, canGiveFeedback: true, isRepresentation: false, priorityScore: 95 }
const day: any = { today: '2026-12-13', ownerMappingAvailable: true, message: null, completed: 0, total: 1, open: 1, progress: 0, groupCounts: { new: 1 },
  tasks: [{ task, group: 'new', subgroup: 'Lead qualifizieren', isNewCustomer: true, overdue: false }], completedTasks: [] }
const customers = Array.from({ length: 51 }, (_, i) => ({ id: `customer-${i}`, name: `Kunde ${String(i + 1).padStart(2, '0')}`, status: 'customer', lastContactAt: i === 0 ? null : `2026-11-${String(Math.max(1, 28 - (i % 27))).padStart(2, '0')}T10:00:00Z`, nextStep: i === 1 ? null : 'Angebot nachfassen', nextStepAt: null, crmUrl: null, lifetimeRevenue: 12000, currency: 'EUR', contactName: 'Ansprechpartner', phone: '+492211234567', email: 'kunde@example.test' }))
const lead = { id: 'lead-1', name: 'Design Büro', companyName: 'Design Büro GmbH', status: 'new', source: 'Inbound', lastContactAt: null, responseDueAt: null, phone: '+492211234567', email: 'lead@example.test', crmUrl: 'https://crm.example.test/leads/1', nextStep: 'Lead qualifizieren', nextStepAt: null }
const numbers = { asOf: '2026-12-13T12:00:00Z', timeZone: 'Europe/Berlin', dataAsOf: '2026-12-13T11:00:00Z', calls: 84, conversations: 31, reachRate: 37, previousWeekCalls: 71, previousWeekConversations: 27, appointmentsCreated: 5, appointmentTarget: null, appointmentTargetReason: 'Wochenziel fehlt', openOffers: 7, openOfferAmount: 142000, openOfferCurrency: 'EUR', wonDeals: 3, wonAmount: 64800, wonCurrency: 'EUR', offerToOrderRate: 33, offersInPeriod: 3, offersWithOrders: 1, monthlyClosureTarget: 6, monthlyClosureTargetReason: null, pacePercent: -10, achievementPercent: 50, targetTodayPercent: 60, remainingClosures: 3, workingDaysRemaining: 11, requiredAppointments: null, appointmentToClosureRate: null, appointmentToClosureRateReason: 'Terminquote fehlt' }
const weekEntry = { id: 'appointment-1', kind: 'appointment', membershipId: 'own', title: 'Produktdemo',
  detail: null, date: '2026-12-17', at: '2026-12-17T09:00:00Z', endsAt: '2026-12-17T09:30:00Z', crmUrl: 'https://crm.example.test/events/1' }
const ownWeek = { startsOn: '2026-12-14', endsOn: '2026-12-20', today: '2026-12-17', timeZone: 'Europe/Berlin',
  hasCrmMapping: true, teams: [], teamId: null, members: [], entries: [weekEntry,
    { ...weekEntry, id: 'task-1', kind: 'task', title: 'Angebot vorbereiten', detail: 'Rückmeldung prüfen.', endsAt: null, crmUrl: null },
    { ...weekEntry, id: 'call-1', kind: 'call', title: 'Rückruf Studio', endsAt: null }] }
const teams = [{ id: 'north', name: 'Vertrieb Nord' }, { id: 'south', name: 'Vertrieb Süd' }]
const ownMember = { id: 'own', email: 'employee@example.test', hasCrmMapping: true }
const colleague = { id: 'colleague', email: 'kollegin@example.test', hasCrmMapping: true }
const requests: {url:string;method:string;body?:unknown}[]=[]
Object.assign(window, { personalSalesRequests: requests })
const context = { activeTenantId: 'tenant', user: { email: 'employee@example.test', roles: ['sales-user'] }, authorizedFetch: async (url: string, init?: RequestInit) => {
  requests.push({url,method:init?.method??'GET',body:init?.body ? JSON.parse(init.body as string) : undefined})
  if(init?.method==='POST') { if(url.includes('/feedback')) { const body=JSON.parse(init.body as string); day.tasks=[];day.completed=1;day.total=1;day.open=0;day.progress=100;day.completedTasks=[{...task,status:'completed',crmCompletedAt:'2026-12-13T12:00:00Z'}];return new Response(null,{status:204}) } if(url.includes('/snooze')) return Response.json({snoozedUntil:'2026-12-14T09:00:00+01:00'}) }
  if(url==='/api/me/day')return Response.json(day)
  if (url === '/api/me/week') return Response.json(ownWeek)
  if (url === '/api/me/team-week' || url === '/api/me/team-week?teamId=north') {
    return Response.json({ ...ownWeek, teamId: 'north', teams, members: [ownMember, colleague], entries: [...ownWeek.entries,
      { ...weekEntry, id: 'call-2', kind: 'call', membershipId: colleague.id, title: 'Vertretungsanruf', endsAt: null }] })
  }
  if (url === '/api/me/team-week?teamId=south') {
    return Response.json({ ...ownWeek, teamId: 'south', teams, members: [ownMember], entries: [] })
  }
  if(url==='/api/me/numbers')return Response.json(numbers)
  if(url.startsWith('/api/me/customers?')) { const u=new URL(url,'https://sales.test'),p=Number(u.searchParams.get('page')??0),q=u.searchParams.get('search')?.toLowerCase()??'';const rows=customers.filter(x=>x.name.toLowerCase().includes(q)).slice(p*50,(p+1)*50);return Response.json({page:p,pageSize:50,total:customers.filter(x=>x.name.toLowerCase().includes(q)).length,withoutNextStep:1,ownerMappingAvailable:true,message:null,items:rows}) }
  if(url.startsWith('/api/me/leads?'))return Response.json({page:0,pageSize:50,total:1,withoutNextStep:1,ownerMappingAvailable:true,message:null,items:[lead]})
  if(url.includes('/customers/customer-'))return Response.json({customer:customers[Number(url.split('customer-').pop())]??customers[0],history:[{type:'Telefonat',title:'Kundenkontakt',detail:'Angebot besprochen',at:'2026-12-03T10:00:00Z',crmUrl:null}],openItems:[{type:'Angebot',title:'Angebot 2026-118',status:'open',at:'2026-12-17T10:00:00Z',amount:24500,currency:'EUR',crmUrl:null}]})
  if(url.includes('/leads/lead-1'))return Response.json({lead,history:[]})
  return Response.json({})
} }
export const useApplicationContext = () => context
