import { useEffect, useState, type FormEvent } from 'react'
import { Navigate } from 'react-router-dom'
import { api } from '../api/client'
import { useAuth } from '../auth/AuthContext'
import type { TaskDto, TaskItemStatus } from '../types'

const statuses: TaskItemStatus[] = ['Todo', 'InProgress', 'Done']

const statusLabels: Record<TaskItemStatus, string> = {
  Todo: 'To do',
  InProgress: 'In progress',
  Done: 'Done',
}

const emptyForm = {
  title: '',
  description: '',
  status: 'Todo' as TaskItemStatus,
  dueDate: '',
}

/** Parse `YYYY-MM-DD` as UTC noon to avoid local timezone day shifts. */
function dueDateToIso(dateOnly: string): string {
  return new Date(`${dateOnly}T12:00:00.000Z`).toISOString()
}

/** Format stored ISO due date using the calendar day, not local midnight shift. */
function formatDueDate(iso: string): string {
  const [year, month, day] = iso.slice(0, 10).split('-').map(Number)
  return new Date(year, month - 1, day).toLocaleDateString()
}

export function TasksPage() {
  const { isAuthenticated, username, logout } = useAuth()
  const [tasks, setTasks] = useState<TaskDto[]>([])
  const [form, setForm] = useState(emptyForm)
  const [editingId, setEditingId] = useState<string | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [success, setSuccess] = useState<string | null>(null)
  const [loading, setLoading] = useState(true)
  const [saving, setSaving] = useState(false)
  const [deletingId, setDeletingId] = useState<string | null>(null)

  useEffect(() => {
    if (!isAuthenticated) {
      setLoading(false)
      return
    }

    let active = true
    ;(async () => {
      try {
        const data = await api.getTasks()
        if (active) setTasks(data)
      } catch (err) {
        if (active) setError(err instanceof Error ? err.message : 'Failed to load tasks')
      } finally {
        if (active) setLoading(false)
      }
    })()

    return () => {
      active = false
    }
  }, [isAuthenticated])

  if (!isAuthenticated) return <Navigate to="/login" replace />

  function focusTitleField() {
    document.getElementById('task-title')?.focus()
  }

  async function onSubmit(e: FormEvent) {
    e.preventDefault()
    setError(null)
    setSuccess(null)
    setSaving(true)
    const payload = {
      title: form.title,
      description: form.description || null,
      status: form.status,
      dueDate: form.dueDate ? dueDateToIso(form.dueDate) : null,
    }

    try {
      if (editingId) {
        const updated = await api.updateTask(editingId, payload)
        setTasks((prev) => prev.map((t) => (t.id === editingId ? updated : t)))
        setSuccess('Task updated.')
      } else {
        const created = await api.createTask(payload)
        setTasks((prev) => [created, ...prev])
        setSuccess('Task created.')
      }
      setForm(emptyForm)
      setEditingId(null)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Save failed')
    } finally {
      setSaving(false)
    }
  }

  function startEdit(task: TaskDto) {
    setEditingId(task.id)
    setError(null)
    setSuccess(null)
    setForm({
      title: task.title,
      description: task.description ?? '',
      status: task.status,
      dueDate: task.dueDate ? task.dueDate.slice(0, 10) : '',
    })
    focusTitleField()
  }

  async function removeTask(id: string, title: string) {
    if (!window.confirm(`Delete “${title}”? This cannot be undone.`)) return

    setError(null)
    setSuccess(null)
    setDeletingId(id)
    try {
      await api.deleteTask(id)
      setTasks((prev) => prev.filter((t) => t.id !== id))
      if (editingId === id) {
        setEditingId(null)
        setForm(emptyForm)
      }
      setSuccess('Task deleted.')
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Delete failed')
    } finally {
      setDeletingId(null)
    }
  }

  return (
    <main className="app-shell">
      <header className="topbar">
        <div>
          <p className="eyebrow">Task Management</p>
          <h1>Your tasks</h1>
        </div>
        <div className="topbar-actions">
          <span className="muted">Signed in as {username}</span>
          <button type="button" className="ghost" onClick={() => void logout()}>
            Sign out
          </button>
        </div>
      </header>

      {error && (
        <p className="status-banner error" role="alert">
          {error}
        </p>
      )}
      {success && (
        <p className="status-banner success" aria-live="polite">
          {success}
        </p>
      )}

      <div className="layout">
        <section className="panel" aria-labelledby="task-form-heading">
          <h2 id="task-form-heading">{editingId ? 'Edit task' : 'New task'}</h2>
          <form
            className="stack"
            onSubmit={onSubmit}
            aria-busy={loading || saving || Boolean(deletingId)}
          >
            <label htmlFor="task-title">
              Title
              <input
                id="task-title"
                value={form.title}
                onChange={(e) => setForm((f) => ({ ...f, title: e.target.value }))}
                required
                maxLength={200}
                disabled={loading || saving || Boolean(deletingId)}
              />
            </label>
            <label htmlFor="task-description">
              Description
              <textarea
                id="task-description"
                value={form.description}
                onChange={(e) => setForm((f) => ({ ...f, description: e.target.value }))}
                rows={4}
                maxLength={2000}
                disabled={loading || saving || Boolean(deletingId)}
              />
            </label>
            <label htmlFor="task-status">
              Status
              <select
                id="task-status"
                value={form.status}
                onChange={(e) => setForm((f) => ({ ...f, status: e.target.value as TaskItemStatus }))}
                disabled={loading || saving || Boolean(deletingId)}
              >
                {statuses.map((s) => (
                  <option key={s} value={s}>
                    {statusLabels[s]}
                  </option>
                ))}
              </select>
            </label>
            <label htmlFor="task-due-date">
              Due date
              <input
                id="task-due-date"
                type="date"
                value={form.dueDate}
                onChange={(e) => setForm((f) => ({ ...f, dueDate: e.target.value }))}
                disabled={loading || saving || Boolean(deletingId)}
              />
            </label>
            <div className="row">
              <button type="submit" disabled={loading || saving || Boolean(deletingId)}>
                {saving ? 'Saving…' : editingId ? 'Update' : 'Create'}
              </button>
              {editingId && (
                <button
                  type="button"
                  className="ghost"
                  disabled={loading || saving || Boolean(deletingId)}
                  onClick={() => {
                    setEditingId(null)
                    setForm(emptyForm)
                    setSuccess(null)
                  }}
                >
                  Cancel
                </button>
              )}
            </div>
          </form>
        </section>

        <section className="panel" aria-labelledby="task-list-heading">
          <h2 id="task-list-heading">List</h2>
          {loading ? (
            <p className="muted" aria-live="polite">
              Loading…
            </p>
          ) : tasks.length === 0 ? (
            <div className="empty-state">
              <p className="muted">No tasks yet. Create your first one.</p>
              <button type="button" className="ghost" onClick={focusTitleField}>
                New task
              </button>
            </div>
          ) : (
            <ul className="task-list">
              {tasks.map((task) => (
                <li key={task.id} className="task-item">
                  <div>
                    <div className="task-title-row">
                      <strong>{task.title}</strong>
                      <span className={`badge status-${task.status}`}>{statusLabels[task.status]}</span>
                    </div>
                    {task.description && <p className="muted">{task.description}</p>}
                    {task.dueDate && <p className="meta">Due {formatDueDate(task.dueDate)}</p>}
                  </div>
                  <div className="row">
                    <button
                      type="button"
                      className="ghost"
                      aria-label={`Edit ${task.title}`}
                      disabled={saving || Boolean(deletingId)}
                      onClick={() => startEdit(task)}
                    >
                      Edit
                    </button>
                    <button
                      type="button"
                      className="danger"
                      aria-label={`Delete ${task.title}`}
                      disabled={saving || Boolean(deletingId)}
                      aria-busy={deletingId === task.id}
                      onClick={() => void removeTask(task.id, task.title)}
                    >
                      {deletingId === task.id ? 'Deleting…' : 'Delete'}
                    </button>
                  </div>
                </li>
              ))}
            </ul>
          )}
        </section>
      </div>
    </main>
  )
}
