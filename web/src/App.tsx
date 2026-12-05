import { useState } from 'react'
import { createApiClient } from './api/client'
import AdminView from './admin/AdminView'
import EmployeeView from './EmployeeView'
import Login from './Login'
import type { Session } from './session'

export const sessionEndedNotice = 'Your session has ended. Log in again.'
export const deactivatedNotice = 'Your account has been deactivated. Ask your admin if this is a mistake.'

export default function App() {
  const [session, setSession] = useState<Session | null>(null)
  const [notice, setNotice] = useState<string | null>(null)

  // The client reads the token from the session's state through this holder, created once.
  const [api] = useState(() => {
    const holder: { token: string | null } = { token: null }
    const client = createApiClient({
      getToken: () => holder.token,
      onUnauthorized: (reason) => {
        holder.token = null
        setSession(null)
        setNotice(reason === 'deactivated' ? deactivatedNotice : sessionEndedNotice)
      },
    })
    return {
      ...client,
      setToken: (token: string | null) => {
        holder.token = token
      },
    }
  })

  function logIn(next: Session) {
    api.setToken(next.token)
    setNotice(null)
    setSession(next)
  }

  function logOut() {
    api.setToken(null)
    setNotice(null)
    setSession(null)
  }

  if (!session) {
    return (
      <main className="app">
        <Login api={api} notice={notice} onLoggedIn={(token, me) => logIn({ token, me })} />
      </main>
    )
  }

  const { me } = session
  return (
    <main className="app">
      <header className="topbar">
        <div>
          <strong>{me.fullName}</strong>
          <span className="muted">
            {' '}
            · {me.companyName} · {me.role === 'CompanyAdmin' ? 'Company admin' : 'Employee'}
          </span>
        </div>
        <button type="button" className="secondary" onClick={logOut}>
          Log out
        </button>
      </header>
      <EmployeeView api={api} />
      {me.role === 'CompanyAdmin' && <AdminView api={api} />}
    </main>
  )
}
