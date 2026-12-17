import type { UserAuthorisationRoute } from '@hammer2fall/identity-platform-react'
import { tenantApplicationPath } from './identityPlatformConfig'

const applicationRouteBase = tenantApplicationPath.routerBasePath.replace(/\/+$/, '') || '/'
export const usageRoute = `${applicationRouteBase === '/' ? '' : applicationRouteBase}/usage`
export const strategyRoute = `${applicationRouteBase === '/' ? '' : applicationRouteBase}/strategy`
export const personalDayRoute = `${applicationRouteBase === '/' ? '' : applicationRouteBase}/my-day`
export const personalWeekRoute = `${applicationRouteBase === '/' ? '' : applicationRouteBase}/my-week`
export const teamWeekRoute = `${applicationRouteBase === '/' ? '' : applicationRouteBase}/team-week`
const legacyTeamWeekRoute = `${personalWeekRoute}/team`
export const personalCustomersRoute = `${applicationRouteBase === '/' ? '' : applicationRouteBase}/my-customers`
export const personalNumbersRoute = `${applicationRouteBase === '/' ? '' : applicationRouteBase}/my-numbers`

const personalSalesRoles = ['sales-user', 'sales-manager', 'sales-management', 'sales-backoffice'] as const

export const personalSalesRoutes = [
  { id: 'my-day', route: personalDayRoute, title: 'Mein Tag', icon: <WorklistIcon />, visibleForRoles: personalSalesRoles },
  { id: 'my-week', route: personalWeekRoute, title: 'Meine Woche', icon: <WorklistIcon />, visibleForRoles: personalSalesRoles },
  { id: 'team-week', route: teamWeekRoute, title: 'Teamwoche', icon: <TeamsIcon />, visibleForRoles: personalSalesRoles },
  { id: 'my-customers', route: personalCustomersRoute, title: 'Meine Kunden', icon: <TeamsIcon />, visibleForRoles: personalSalesRoles },
  { id: 'my-numbers', route: personalNumbersRoute, title: 'Meine Zahlen', icon: <UsageIcon />, visibleForRoles: personalSalesRoles },
] as const satisfies readonly UserAuthorisationRoute[]

export const salesRoutes: readonly UserAuthorisationRoute[] = [
  ...personalSalesRoutes,
  {
    id: 'my-tasks',
    route: `${applicationRouteBase === '/' ? '' : applicationRouteBase}/my-tasks`,
    title: 'Meine Aufgaben',
    icon: <WorklistIcon />,
    visibleForRoles: ['sales-user', 'sales-manager', 'sales-management', 'sales-backoffice'],
  },
  {
    id: 'worklist',
    route: `${applicationRouteBase === '/' ? '' : applicationRouteBase}/worklist`,
    title: 'Arbeit',
    icon: <WorklistIcon />,
    visibleForRoles: ['sales-user', 'sales-manager', 'sales-management', 'sales-backoffice'],
  },
  {
    id: 'dashboard',
    route: `${applicationRouteBase === '/' ? '' : applicationRouteBase}/reports`,
    title: 'Steuerung',
    icon: <LayoutIcon />,
    visibleForRoles: ['sales-user', 'sales-manager', 'sales-management', 'sales-backoffice'],
  },
  {
    id: 'teams',
    route: `${applicationRouteBase === '/' ? '' : applicationRouteBase}/teams`,
    title: 'Teams',
    icon: <TeamsIcon />,
    visibleForRoles: ['sales-user', 'sales-manager', 'sales-management', 'sales-backoffice'],
  },
  {
    id: 'owner-mappings',
    route: `${applicationRouteBase === '/' ? '' : applicationRouteBase}/owner-mappings`,
    title: 'CRM-Benutzerzuordnung',
    icon: <TeamsIcon />,
    visibleForRoles: ['sales-user', 'sales-manager', 'sales-management', 'sales-backoffice'],
    tenantAdminOnly: true,
  },
  {
    id: 'task-goal-profiles',
    route: `${applicationRouteBase === '/' ? '' : applicationRouteBase}/task-goal-profiles`,
    title: 'Verteilregeln',
    icon: <WorklistIcon />,
    visibleForRoles: ['sales-user', 'sales-manager', 'sales-management', 'sales-backoffice'],
  },
  {
    id: 'task-rules',
    route: `${applicationRouteBase === '/' ? '' : applicationRouteBase}/task-rules`,
    title: 'Aufgabenfilter',
    icon: <WorklistIcon />,
    visibleForRoles: ['sales-user', 'sales-manager', 'sales-management', 'sales-backoffice'],
    tenantAdminOnly: true,
  },
  {
    id: 'import',
    route: `${applicationRouteBase === '/' ? '' : applicationRouteBase}/import`,
    title: 'Import',
    icon: <ImportIcon />,
    visibleForRoles: ['sales-user', 'sales-manager', 'sales-management', 'sales-backoffice'],
    tenantAdminOnly: true,
  },
  {
    id: 'usage',
    route: usageRoute,
    title: 'Usage',
    icon: <UsageIcon />,
    visibleForRoles: ['sales-user', 'sales-manager', 'sales-management', 'sales-backoffice'],
    tenantAdminOnly: true,
  },
  {
    id: 'dashboard-layout',
    route: `${applicationRouteBase === '/' ? '' : applicationRouteBase}/settings/dashboard`,
    title: 'Reportseite gestalten',
    icon: <LayoutIcon />,
    tenantAdminOnly: true,
  },
]

export type SalesRouteId = 'my-day' | 'my-week' | 'team-week' | 'my-customers' | 'my-numbers' | 'my-tasks' | 'dashboard' | 'worklist' | 'import' | 'usage' | 'dashboard-layout' | 'teams' | 'task-goal-profiles' | 'task-rules' | 'strategy' | 'owner-mappings'

// Use sibling paths so the shell highlights only one entry.
export function canonicalSalesEntryPath(pathname: string): string {
  const path = normalizePathname(pathname)
  if (path === applicationRouteBase) return personalDayRoute
  if (path === legacyTeamWeekRoute) return teamWeekRoute
  return pathname
}

export function resolveSalesRoute(pathname: string): SalesRouteId {
  const importRoute = salesRoutes.find(route => route.id === 'import')
  if (!importRoute) return 'my-tasks'

  const currentPath = normalizePathname(pathname)
  if (currentPath === normalizePathname(applicationRouteBase)) return 'my-day'
  if (currentPath === normalizePathname(personalDayRoute)) return 'my-day'
  if (currentPath === normalizePathname(personalWeekRoute)) return 'my-week'
  if (currentPath === teamWeekRoute || currentPath === legacyTeamWeekRoute) return 'team-week'
  if (currentPath === normalizePathname(personalCustomersRoute) || currentPath.startsWith(`${normalizePathname(personalCustomersRoute)}/`)) return 'my-customers'
  if (currentPath === normalizePathname(personalNumbersRoute)) return 'my-numbers'
  const myTasksPath = normalizePathname(salesRoutes.find(route => route.id === 'my-tasks')!.route)
  if (currentPath === myTasksPath || currentPath.startsWith(`${myTasksPath}/`)) return 'my-tasks'
  const ownerPath = normalizePathname(salesRoutes.find(route => route.id === 'owner-mappings')!.route)
  if (currentPath === ownerPath || currentPath.startsWith(`${ownerPath}/`)) return 'owner-mappings'
  const rulesPath = normalizePathname(salesRoutes.find(route => route.id === 'task-rules')!.route)
  if (currentPath === rulesPath || currentPath.startsWith(`${rulesPath}/`)) return 'task-rules'
  const strategyPath = normalizePathname(strategyRoute)
  if (currentPath === strategyPath) return 'strategy'
  const worklistPath = normalizePathname(salesRoutes.find(route => route.id === 'worklist')!.route)
  if (currentPath === worklistPath || currentPath.startsWith(`${worklistPath}/`)) return 'worklist'
  const profilesPath = normalizePathname(salesRoutes.find(route => route.id === 'task-goal-profiles')!.route)
  if (currentPath === profilesPath || currentPath.startsWith(`${profilesPath}/`)) return 'task-goal-profiles'
  const teamsPath = normalizePathname(salesRoutes.find(route => route.id === 'teams')!.route)
  if (currentPath === teamsPath || currentPath.startsWith(`${teamsPath}/`)) return 'teams'
  const dashboardLayoutRoute = salesRoutes.find(route => route.id === 'dashboard-layout')
  if (dashboardLayoutRoute) {
    const dashboardLayoutPath = normalizePathname(new URL(dashboardLayoutRoute.route, window.location.origin).pathname)
    if (currentPath === dashboardLayoutPath || currentPath.startsWith(`${dashboardLayoutPath}/`)) return 'dashboard-layout'
  }
  const importPath = normalizePathname(new URL(importRoute.route, window.location.origin).pathname)
  if (currentPath === importPath || currentPath.startsWith(`${importPath}/`)) return 'import'
  const usagePath = normalizePathname(new URL(usageRoute, window.location.origin).pathname)
  if (currentPath === usagePath || currentPath.startsWith(`${usagePath}/`)) return 'usage'
  const reportRoute = salesRoutes.find(route => route.id === 'dashboard')
  if (reportRoute) {
    const reportPath = normalizePathname(new URL(reportRoute.route, window.location.origin).pathname)
    if (currentPath === reportPath || currentPath.startsWith(`${reportPath}/`)) return 'dashboard'
  }
  return 'my-tasks'
}

function normalizePathname(pathname: string): string {
  return pathname.replace(/\/+$/, '') || '/'
}

function ImportIcon() {
  return (
    <svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" strokeWidth="1.8">
      <path d="M12 3v12m0 0 4-4m-4 4-4-4" />
      <path d="M5 15v5h14v-5" />
    </svg>
  )
}

function UsageIcon() {
  return (
    <svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" strokeWidth="1.8">
      <path d="M5 19V9m7 10V5m7 14v-7" /><path d="M3 19h18" />
    </svg>
  )
}

function WorklistIcon() {
  return (
    <svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" strokeWidth="1.8">
      <path d="M5 4h14v16H5zM8 8h8M8 12h8M8 16h5" />
    </svg>
  )
}

function LayoutIcon() {
  return (
    <svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" strokeWidth="1.8">
      <rect x="4" y="4" width="6" height="6" rx="1" /><rect x="14" y="4" width="6" height="6" rx="1" /><rect x="4" y="14" width="6" height="6" rx="1" /><rect x="14" y="14" width="6" height="6" rx="1" />
    </svg>
  )
}

function TeamsIcon() {
  return <svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" strokeWidth="1.8" aria-hidden="true">
    <circle cx="9" cy="7" r="3" /><path d="M3 21v-3a6 6 0 0 1 12 0v3M16 4a3 3 0 0 1 0 6M18 13a5 5 0 0 1 3 5v3" />
  </svg>
}
