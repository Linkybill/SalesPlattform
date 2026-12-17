import { useEffect, useState } from 'react'
import type { MouseEvent } from 'react'
import { useApplicationContext } from '@hammer2fall/identity-platform-react'
import { safeCrmUrl } from './ReportEvidence'
import { personalWeekRoute, teamWeekRoute } from './salesRoutes'
import './salesWeek.css'

type Kind = 'task' | 'call' | 'appointment'
type WeekEntry = {
  id: string
  kind: Kind
  membershipId: string
  title: string
  detail: string | null
  date: string | null
  at: string | null
  endsAt: string | null
  crmUrl: string | null
}
type Week = {
  startsOn: string
  endsOn: string
  today: string
  timeZone: string
  hasCrmMapping: boolean
  teams: { id: string; name: string }[]
  teamId: string | null
  members: { id: string; email: string; hasCrmMapping: boolean }[]
  entries: WeekEntry[]
}

const kinds = {
  task: { singular: 'Aufgabe', plural: 'Aufgaben' },
  call: { singular: 'Anruf', plural: 'Anrufe' },
  appointment: { singular: 'Termin', plural: 'Termine' },
} as const
const filters = ['all', 'task', 'call', 'appointment'] as const
const fullDate = new Intl.DateTimeFormat('de-DE', { timeZone: 'UTC', dateStyle: 'medium' })
const dayHeading = new Intl.DateTimeFormat('de-DE', { timeZone: 'UTC', weekday: 'long', day: 'numeric', month: 'long' })
const displayDate = (date: string) => fullDate.format(new Date(date))

function openWeekView(event: MouseEvent<HTMLAnchorElement>, path: string) {
  if (event.button !== 0 || event.ctrlKey || event.metaKey || event.altKey || event.shiftKey) return
  event.preventDefault()
  if (window.location.pathname === path) return
  window.history.pushState(null, '', path)
  window.dispatchEvent(new PopStateEvent('popstate'))
}

export function SalesWeekPage({ teamView }: { teamView: boolean }) {
  const { activeTenantId, authorizedFetch, user } = useApplicationContext()
  const ready = Boolean(activeTenantId && user)
  const [teamId, setTeamId] = useState('')
  const [memberId, setMemberId] = useState('')
  const [kind, setKind] = useState<(typeof filters)[number]>('all')
  const [refresh, setRefresh] = useState(0)
  const [result, setResult] = useState<{ path: string; refresh: number; data?: Week; error?: string }>()
  const [teams, setTeams] = useState<Week['teams']>([])
  const path = teamView ? '/api/me/team-week' + (teamId ? `?teamId=${encodeURIComponent(teamId)}` : '') : '/api/me/week'

  useEffect(() => {
    if (!ready) return
    const request = new AbortController()
    async function load() {
      try {
        const response = await authorizedFetch(path, { signal: request.signal })
        if (request.signal.aborted) return
        if (response.status === 404 && teamId) {
          setTeamId('')
          setMemberId('')
          return
        }
        if (!response.ok) throw new Error('Die Wochenübersicht konnte nicht geladen werden.')
        const data = await response.json() as Week
        if (!request.signal.aborted) {
          setResult({ path, refresh, data })
          setTeams(data.teams)
        }
      } catch {
        if (!request.signal.aborted) setResult({ path, refresh, error: 'Die Wochenübersicht konnte nicht geladen werden.' })
      }
    }
    void load()
    return () => request.abort()
  }, [authorizedFetch, path, ready, refresh, teamId])

  const current = result?.path === path && result.refresh === refresh ? result : undefined
  const week = current?.data
  const member = week?.members.find(person => person.id === memberId)
  const teamSelected = week?.teamId ?? teamId
  const title = teamView ? 'Teamwoche' : 'Meine Woche'

  return <main className="sales-page sales-week">
    <div className="sales-week-panel">
      <nav className="sales-week-tabs" aria-label="Wochenansichten">
        <a href={personalWeekRoute} aria-current={teamView ? undefined : 'page'} onClick={event => openWeekView(event, personalWeekRoute)}>Meine Woche</a>
        <a href={teamWeekRoute} aria-current={teamView ? 'page' : undefined} onClick={event => openWeekView(event, teamWeekRoute)}>Teamwoche</a>
      </nav>
      <header className="sales-week-header">
        <div>
          <h1>{title}</h1>
          {week && <p><time dateTime={week.startsOn}>{displayDate(week.startsOn)}</time> – <time dateTime={week.endsOn}>{displayDate(week.endsOn)}</time></p>}
        </div>
        {ready && <button type="button" className="secondary-button" disabled={!current} onClick={() => setRefresh(count => count + 1)}>Aktualisieren</button>}
      </header>
      {teamView && teams.length > 0 && <div className="sales-week-team-tools">
        <label>Team
          <select value={teamSelected || teams[0].id} onChange={event => {
            setTeamId(event.target.value)
            setMemberId('')
          }}>
            {teams.map(team => <option key={team.id} value={team.id}>{team.name}</option>)}
          </select>
        </label>
        <label>Mitarbeitende
          <select value={member?.id ?? ''} disabled={!week} onChange={event => setMemberId(event.target.value)}>
            <option value="">Alle Mitarbeitenden</option>
            {week?.members.map(person => <option key={person.id} value={person.id}>{person.email}</option>)}
          </select>
        </label>
      </div>}
      {!ready && <p className="sales-week-message">Bitte anmelden und einen Mandanten auswählen.</p>}
      {ready && !current && <p className="sales-week-message" role="status">Die Woche wird geladen …</p>}
      {current?.error && <p className="sales-week-message" role="alert">{current.error}</p>}
      {week && teamView && !week.teamId && <p className="sales-week-message">Du bist keinem aktiven Vertriebsteam zugeordnet.</p>}
      {week && (!teamView || week.teamId) && <WeekAgenda week={week} teamView={teamView}
        memberId={member?.id} kind={kind} onFilter={setKind} />}
    </div>
  </main>
}

function WeekAgenda({ week, teamView, memberId, kind, onFilter }: {
  week: Week; teamView: boolean; memberId?: string
  kind: (typeof filters)[number]; onFilter: (kind: (typeof filters)[number]) => void
}) {
  const entries = week.entries.filter(entry => !memberId || entry.membershipId === memberId)
  const members = new Map(week.members.map(member => [member.id, member]))
  const missingCrm = teamView
    ? week.members.some(member => (!memberId || member.id === memberId) && !member.hasCrmMapping)
    : !week.hasCrmMapping
  const visible = entries.filter(entry => kind === 'all' || entry.kind === kind)
  const byDay = new Map<string, WeekEntry[]>()
  for (const entry of visible) {
    const day = !entry.date ? 'undated' : entry.date < week.startsOn ? 'earlier' : entry.date
    const items = byDay.get(day) ?? []
    items.push(entry)
    byDay.set(day, items)
  }
  const monday = Date.parse(week.startsOn)
  const days = Array.from({ length: 7 }, (_, index) => {
    const date = new Date(monday + index * 86_400_000)
    return { day: date.toISOString().slice(0, 10), title: dayHeading.format(date) }
  })
  const groups = [{ day: 'earlier', title: 'Offen aus früheren Wochen' }, ...days, { day: 'undated', title: 'Ohne Datum' }]
  const clock = new Intl.DateTimeFormat('de-DE', { timeZone: week.timeZone, hour: '2-digit', minute: '2-digit' })
  const dateAndTime = new Intl.DateTimeFormat('de-DE', { timeZone: week.timeZone, day: 'numeric', month: 'short', hour: '2-digit', minute: '2-digit' })
  const localDate = new Intl.DateTimeFormat('de-DE', { timeZone: week.timeZone, dateStyle: 'medium' })

  return <>
    {missingCrm && <p className="sales-week-message sales-week-warning">Bei fehlender CRM-Zuordnung können Anrufe und Termine fehlen.</p>}
    <div className="sales-week-filters" role="group" aria-label="Vorgangsart">
      {filters.map(filter => <button key={filter} type="button" aria-pressed={kind === filter} onClick={() => onFilter(filter)}>
        {filter === 'all' ? 'Alle' : kinds[filter].plural}
        <span>{filter === 'all' ? entries.length : entries.filter(entry => entry.kind === filter).length}</span>
      </button>)}
    </div>
    {!visible.length && <p className="sales-week-message">Keine Einträge für diese Auswahl.</p>}
    {visible.length > 0 && <div className="sales-week-agenda">
      {groups.filter(group => (group.day !== 'earlier' && group.day !== 'undated') || byDay.has(group.day)).map(group =>
        <section key={group.day} className="sales-week-day" aria-labelledby={`week-${group.day}`}>
          <header>
            <h2 id={`week-${group.day}`}>{group.title}</h2>
            {group.day === week.today && <span className="sales-week-today">Heute</span>}
          </header>
          {byDay.has(group.day) ? <ul>
            {byDay.get(group.day)!.map(entry => {
              const crmUrl = safeCrmUrl(entry.crmUrl)
              const at = entry.at ? new Date(entry.at) : null
              const endsAt = entry.endsAt ? new Date(entry.endsAt) : null
              const spansDays = at && endsAt && localDate.format(at) !== localDate.format(endsAt)
              return <li key={`${entry.kind}-${entry.id}`} className="sales-week-entry">
                <div className="sales-week-entry-when">
                  <span className={`sales-week-kind ${entry.kind}`}>{kinds[entry.kind].singular}</span>
                  {at && entry.kind !== 'task' && <span>
                    <time dateTime={entry.at!}>{(spansDays ? dateAndTime : clock).format(at)}</time>
                    {endsAt && <> – <time dateTime={entry.endsAt!}>{(spansDays ? dateAndTime : clock).format(endsAt)}</time></>}
                  </span>}
                  {entry.date && group.day === 'earlier' && <time dateTime={entry.date}>{displayDate(entry.date)}</time>}
                </div>
                <div className="sales-week-entry-title">
                  <strong>{entry.title}</strong>
                  {entry.detail && <p>{entry.detail}</p>}
                </div>
                {teamView && <span className="sales-week-owner">{members.get(entry.membershipId)?.email}</span>}
                {crmUrl && <a className="sales-week-crm" href={crmUrl} target="_blank" rel="noopener noreferrer"
                  aria-label={`${entry.title} im CRM öffnen`}>Im CRM öffnen ↗</a>}
              </li>
            })}
          </ul> : <p className="sales-week-empty-day">Keine Einträge</p>}
        </section>)}
    </div>}
  </>
}
