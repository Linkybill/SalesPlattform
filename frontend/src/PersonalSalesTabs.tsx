import { personalSalesRoutes } from './salesRoutes'
import './personalSalesTabs.css'

type PersonalSalesView = (typeof personalSalesRoutes)[number]['id']

const dayLabel = new Intl.DateTimeFormat('de-DE', { weekday: 'short', day: '2-digit', month: '2-digit' })

export function PersonalSalesTabs({ active, date }: { active: PersonalSalesView; date?: string }) {
  return <nav className="personal-top-tabs" aria-label="Persönlicher Bereich">
    {personalSalesRoutes.map(({ id, route, title }) => <a key={id} href={route} aria-current={active === id ? 'page' : undefined}
      onClick={event => {
        if (event.button !== 0 || event.ctrlKey || event.metaKey || event.altKey || event.shiftKey) return
        event.preventDefault()
        if (window.location.pathname === route) return
        window.history.pushState(null, '', route)
        window.dispatchEvent(new PopStateEvent('popstate'))
      }}>{title}</a>)}
    {active === 'my-day' && <time>{dayLabel.format(date ? new Date(`${date}T12:00:00`) : new Date())}</time>}
  </nav>
}
