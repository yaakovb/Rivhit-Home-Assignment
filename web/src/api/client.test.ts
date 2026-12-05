import { afterEach, describe, expect, it, vi } from 'vitest'
import { ApiError, createApiClient, unreachableMessage } from './client'
import { json, problem, stubFetch } from '../test/http'

afterEach(() => vi.unstubAllGlobals())

function client(token: string | null = null) {
  const onUnauthorized = vi.fn()
  return { api: createApiClient({ getToken: () => token, onUnauthorized }), onUnauthorized }
}

async function failure(promise: Promise<unknown>): Promise<ApiError> {
  try {
    await promise
  } catch (e) {
    if (e instanceof ApiError) return e
    throw e
  }
  throw new Error('expected the request to fail')
}

describe('the API client', () => {
  it('sends the token as a bearer header', async () => {
    const sent = stubFetch(() => json(200, {}))
    await client('abc').api.me()
    expect(sent[0]?.headers.Authorization).toBe('Bearer abc')
  })

  it('sends no Authorization header without a token', async () => {
    const sent = stubFetch(() => json(200, {}))
    await client(null).api.me()
    expect(sent[0]?.headers.Authorization).toBeUndefined()
  })

  it('uses a token passed to me() over the session', async () => {
    const sent = stubFetch(() => json(200, {}))
    await client(null).api.me('fresh')
    expect(sent[0]?.headers.Authorization).toBe('Bearer fresh')
  })

  it('posts the login as JSON to a relative /api path', async () => {
    const sent = stubFetch(() => json(200, {}))
    await client().api.login('a@b.example', 'secret-password')
    expect(sent[0]).toMatchObject({ method: 'POST', path: '/api/auth/login' })
    expect(sent[0]?.headers['Content-Type']).toBe('application/json')
    expect(JSON.parse(sent[0]?.body ?? '')).toEqual({ email: 'a@b.example', password: 'secret-password' })
  })

  it("turns a problem response into an error with the problem's detail", async () => {
    stubFetch(() => problem(409, 'Already clocked in', 'You already have an open shift.'))
    const error = await failure(client('t').api.me())
    expect(error.status).toBe(409)
    expect(error.message).toBe('You already have an open shift.')
    expect(error.problem?.title).toBe('Already clocked in')
  })

  it('shows the first validation message of a 400', async () => {
    stubFetch(() => problem(400, 'One or more validation errors occurred.', undefined, { errors: { email: ['Email is required.'] } }))
    const error = await failure(client().api.login('', ''))
    expect(error.message).toBe('Email is required.')
  })

  it('ends the session on a 401 to a request that carried a token', async () => {
    stubFetch(() => problem(401, 'Unauthorized'))
    const { api, onUnauthorized } = client('expired')
    await failure(api.me())
    expect(onUnauthorized).toHaveBeenCalledExactlyOnceWith('expired')
  })

  it('ends the session on a 403 for a deactivated caller', async () => {
    stubFetch(() => problem(403, 'Employee deactivated', "A deactivated employee can't use the time clock."))
    const { api, onUnauthorized } = client('token')
    await failure(api.me())
    expect(onUnauthorized).toHaveBeenCalledWith('deactivated')
  })

  it("keeps the session on a role's 403", async () => {
    stubFetch(() => problem(403, 'Forbidden'))
    const { api, onUnauthorized } = client('token')
    expect((await failure(api.me())).status).toBe(403)
    expect(onUnauthorized).not.toHaveBeenCalled()
  })

  it('does not end a session on a failed login, which carries no token', async () => {
    stubFetch(() => problem(401, 'Login failed', 'The email or password is wrong.'))
    const { api, onUnauthorized } = client(null)
    const error = await failure(api.login('a@b.example', 'wrong-password'))
    expect(error.message).toBe('The email or password is wrong.')
    expect(onUnauthorized).not.toHaveBeenCalled()
  })

  it('reports an unreachable server when fetch fails', async () => {
    stubFetch(() => {
      throw new TypeError('Failed to fetch')
    })
    const error = await failure(client().api.me())
    expect(error.status).toBe(0)
    expect(error.message).toBe(unreachableMessage)
  })

  it('reports an unreachable server when the dev proxy answers without a problem body', async () => {
    stubFetch(() => new Response('connect ECONNREFUSED', { status: 502 }))
    const error = await failure(client().api.me())
    expect(error.status).toBe(0)
  })

  it('keeps a 503 problem from the API as a 503, not as unreachable', async () => {
    stubFetch(() => problem(503, 'Time source unavailable', 'Try again in a moment.'))
    const error = await failure(client('t').api.me())
    expect(error.status).toBe(503)
  })
})
