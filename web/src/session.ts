import type { Me } from './api/types'

// A logged-in user. Held in React state only, so a reload means logging in again (D-060).
export interface Session {
  token: string
  me: Me
}
