// Frontend API module: centralize authenticated HTTP requests and in-memory current-user state.
const base = (import.meta.env.VITE_API_BASE_URL || 'http://localhost:5012').replace(/\/$/, '')

// Send an API request with the browser-session cookie and normalize JSON or text responses.
export async function apiRequest(path, options = {}) {
  const response = await fetch(base + path, {
    ...options,
    credentials: 'include',
    headers: {
      ...(options.body ? { 'Content-Type': 'application/json' } : {}),
      ...options.headers
    }
  })

  const responseText = await response.text()
  let data = null

  if (responseText) {
    try {
      data = JSON.parse(responseText)
    } catch {
      data = { message: responseText }
    }
  }

  if (!response.ok) {
    const error = new Error(data?.message || data?.title || `HTTP ${response.status}`)
    error.status = response.status
    throw error
  }

  return data
}

let currentUser = null
let currentUserChecked = false
let currentUserRequest = null
const currentUserListeners = new Set()

// Update the in-memory authenticated user and notify subscribed UI components.
export function setCurrentUser(user) {
  currentUser = user
  currentUserChecked = true
  currentUserListeners.forEach(listener => listener(user))
}

// Subscribe to current-user changes; return an unsubscribe function for component cleanup.
export function subscribeCurrentUser(listener) {
  currentUserListeners.add(listener)
  return () => currentUserListeners.delete(listener)
}

// Return the current user cached in this page's memory.
export function getCurrentUser() {
  return currentUser
}

// Resolve the server-side session once, reuse any in-flight request, and cache an unauthenticated result.
// This prevents repeated /api/auth/me calls during route transitions.
export async function loadCurrentUser() {
  if (currentUserChecked) return currentUser
  if (currentUserRequest) return currentUserRequest

  currentUserRequest = apiRequest('/api/auth/me')
    .then(user => {
      currentUser = user
      currentUserChecked = true
      return user
    })
    .catch(error => {
      if (error.status === 401) {
        currentUser = null
        currentUserChecked = true
        return null
      }
      throw error
    })
    .finally(() => {
      currentUserRequest = null
    })

  return currentUserRequest
}
