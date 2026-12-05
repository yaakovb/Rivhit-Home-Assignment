import { useEffect, useState, type FormEvent } from 'react'
import { ApiError, type ApiClient } from '../api/client'
import type { EmployeeSummary, Role } from '../api/types'
import EmployeeMonthWindow from './EmployeeMonthWindow'

interface EmployeesProps {
  api: ApiClient
  onChanged: () => void
}

const emptyForm = { email: '', fullName: '', role: 'Employee' as Role, password: '' }

// The company's employees: list, create with an initial password, deactivate (D-062) and reactivate
// (D-071), and a window
// with one employee's month (D-069). The server checks every action; hiding nothing here is a check.
export default function Employees({ api, onChanged }: EmployeesProps) {
  const [employees, setEmployees] = useState<EmployeeSummary[] | null>(null)
  const [version, setVersion] = useState(0)
  const [form, setForm] = useState(emptyForm)
  const [message, setMessage] = useState<{ kind: 'error' | 'notice'; text: string } | null>(null)
  const [busy, setBusy] = useState(false)
  const [openEmployee, setOpenEmployee] = useState<number | null>(null)

  useEffect(() => {
    let live = true
    api.employees().then(
      (list) => live && setEmployees(list),
      (e: unknown) => live && showError(e),
    )
    return () => {
      live = false
    }
  }, [api, version])

  function showError(e: unknown) {
    // A 401 has already returned the app to the login.
    if (e instanceof ApiError && e.status !== 401) setMessage({ kind: 'error', text: e.message })
  }

  async function create(event: FormEvent) {
    event.preventDefault()
    setBusy(true)
    setMessage(null)
    try {
      const created = await api.createEmployee(form)
      setForm(emptyForm)
      setMessage({ kind: 'notice', text: `${created.fullName} can now log in with the initial password.` })
      setVersion((v) => v + 1)
    } catch (e) {
      showError(e)
    } finally {
      setBusy(false)
    }
  }

  async function reactivate(employee: EmployeeSummary) {
    setMessage(null)
    try {
      await api.reactivate(employee.id)
      setVersion((v) => v + 1)
      onChanged()
    } catch (e) {
      showError(e)
    }
  }

  async function deactivate(employee: EmployeeSummary) {
    if (!window.confirm(`Deactivate ${employee.fullName}? They can no longer log in or clock. Their shifts stay.`)) return
    setMessage(null)
    try {
      await api.deactivate(employee.id)
      setVersion((v) => v + 1)
      onChanged()
    } catch (e) {
      showError(e)
    }
  }

  return (
    <section className="card">
      <h2>Employees</h2>
      {message && (
        <p role={message.kind === 'error' ? 'alert' : 'status'} className={message.kind}>
          {message.text}
        </p>
      )}
      {employees && (
        <table className="shifts">
          <thead>
            <tr>
              <th scope="col">Name</th>
              <th scope="col">Email</th>
              <th scope="col">Role</th>
              <th scope="col">Status</th>
              <th scope="col">
                <span className="visually-hidden">Actions</span>
              </th>
            </tr>
          </thead>
          <tbody>
            {employees.map((employee) => (
              <tr key={employee.id}>
                <td>
                  <button type="button" className="link" onClick={() => setOpenEmployee(employee.id)}>
                    {employee.fullName}
                  </button>
                </td>
                <td>{employee.email}</td>
                <td>{employee.role === 'CompanyAdmin' ? 'Admin' : 'Employee'}</td>
                <td>{employee.isActive ? 'Active' : 'Deactivated'}</td>
                <td>
                  {employee.isActive ? (
                    <button
                      type="button"
                      className="secondary"
                      aria-label={`Deactivate ${employee.fullName}`}
                      onClick={() => void deactivate(employee)}
                    >
                      Deactivate
                    </button>
                  ) : (
                    <button
                      type="button"
                      className="secondary"
                      aria-label={`Reactivate ${employee.fullName}`}
                      onClick={() => void reactivate(employee)}
                    >
                      Reactivate
                    </button>
                  )}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      )}

      <h3>Add an employee</h3>
      <form className="create" onSubmit={create}>
        <label>
          Full name
          <input required value={form.fullName} onChange={(e) => setForm({ ...form, fullName: e.target.value })} />
        </label>
        <label>
          Email
          <input type="email" required value={form.email} onChange={(e) => setForm({ ...form, email: e.target.value })} />
        </label>
        <label>
          Role
          <select value={form.role} onChange={(e) => setForm({ ...form, role: e.target.value as Role })}>
            <option value="Employee">Employee</option>
            <option value="CompanyAdmin">Admin</option>
          </select>
        </label>
        <label>
          Initial password
          <input
            type="password"
            autoComplete="new-password"
            required
            minLength={10}
            value={form.password}
            onChange={(e) => setForm({ ...form, password: e.target.value })}
          />
        </label>
        <button type="submit" disabled={busy}>
          Add
        </button>
      </form>

      {openEmployee !== null && (
        <EmployeeMonthWindow api={api} employeeId={openEmployee} onClose={() => setOpenEmployee(null)} />
      )}
    </section>
  )
}
