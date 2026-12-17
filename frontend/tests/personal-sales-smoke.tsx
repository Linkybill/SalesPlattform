import { useEffect, useState } from 'react'
import { createRoot } from 'react-dom/client'
import { MySalesWorkspace } from '../src/MySalesWorkspace'
import { SalesWeekPage } from '../src/SalesWeekPage'
import { resolveSalesRoute } from '../src/salesRoutes'
import '../src/styles.css'
function Router() {
  const [path, setPath] = useState(location.pathname)
  useEffect(() => {
    const changed = () => setPath(location.pathname)
    addEventListener('popstate', changed)
    return () => removeEventListener('popstate', changed)
  }, [])
  const route = resolveSalesRoute(path)
  if (route === 'my-week' || route === 'team-week') return <SalesWeekPage key={route} teamView={route === 'team-week'} />
  const view = route === 'my-customers' || route === 'my-numbers' ? route : 'my-day'
  return <MySalesWorkspace initialView={view} />
}
createRoot(document.getElementById('root')!).render(<Router />)
