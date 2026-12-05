import { useState } from 'react'
import type { ApiClient } from '../api/client'
import Employees from './Employees'
import OverdueList from './OverdueList'

// The company admin's screens (D-068). Shown only to a CompanyAdmin, but the server's
// CompanyAdmin policy is the check (D-062), not this.
export default function AdminView({ api }: { api: ApiClient }) {
  // Deactivating an employee can change the overdue list's names, so it reloads.
  const [version, setVersion] = useState(0)
  return (
    <>
      <OverdueList api={api} version={version} />
      <Employees api={api} onChanged={() => setVersion((v) => v + 1)} />
    </>
  )
}
