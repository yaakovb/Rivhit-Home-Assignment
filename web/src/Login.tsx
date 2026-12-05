import { useState, type FormEvent } from 'react'
import { ApiError, type ApiClient } from './api/client'
import type { Me } from './api/types'

interface LoginProps {
  api: ApiClient
  onLoggedIn: (token: string, me: Me) => void
  notice?: string | null
}

export default function Login({ api, onLoggedIn, notice }: LoginProps) {
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  async function submit(event: FormEvent) {
    event.preventDefault()
    setBusy(true)
    setError(null)
    try {
      const { accessToken } = await api.login(email, password)
      const me = await api.me(accessToken)
      onLoggedIn(accessToken, me)
    } catch (e) {
      setError(e instanceof ApiError ? e.message : 'Login failed.')
      setBusy(false)
    }
  }

  return (
    <form className="card login" onSubmit={submit}>
      <h1>Time Clock</h1>
      {notice && <p className="notice">{notice}</p>}
      <label>
        Email
        <input type="email" autoComplete="username" required value={email} onChange={(e) => setEmail(e.target.value)} />
      </label>
      <label>
        Password
        <input type="password" autoComplete="current-password" required value={password} onChange={(e) => setPassword(e.target.value)} />
      </label>
      {error && <p role="alert" className="error">{error}</p>}
      <button type="submit" disabled={busy}>{busy ? 'Logging in…' : 'Log in'}</button>
    </form>
  )
}
