import { useEffect, useState, type FormEvent } from 'react'
import { Navigate } from 'react-router-dom'
import { api } from '../api/client'
import { useAuth } from '../auth/AuthContext'
import type { TaskDto, TaskItemStatus } from '../types'

const statuses: TaskItemStatus[] = ['Todo', 'InProgress', 'Done']

const emptyForm = {
  title: '',
  description: '',
  status: 'Todo' as TaskItemStatus,
  dueDate: '',
}

export function TasksPage() {
  const { isAuthenticated, username, logout } = useAuth()
  const [tasks, setTasks] = useState<TaskDto[]>([])
  const [form, setForm] = useState(emptyForm)
  const [editingId, setEditingId] = useState<string | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [loading, setLoading] = useState(true)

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

  async function onSubmit(e: FormEvent) {
    e.preventDefault()
    setError(null)
    const payload = {
      title: form.title,
      description: form.description || null,
      status: form.status,
      dueDate: form.dueDate ? new Date(form.dueDate).toISOString() : null,
    }

    try {
      if (editingId) {
        const updated = await api.updateTask(editingId, payload)
        setTasks((prev) => prev.map((t) => (t.id === editingId ? updated : t)))
      } else {
        const created = await api.createTask(payload)
        setTasks((prev) => [created, ...prev])
      }
      setForm(emptyForm)
      setEditingId(null)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Save failed')
    }
  }

  function startEdit(task: TaskDto) {
    setEditingId(task.id)
    setForm({
      title: task.title,
      description: task.description ?? '',
      status: task.status,
      dueDate: task.dueDate ? task.dueDate.slice(0, 10) : '',
    })
  }

  async function removeTask(id: string) {
    setError(null)
    try {
      await api.deleteTask(id)
      setTasks((prev) => prev.filter((t) => t.id !== id))
      if (editingId === id) {
        setEditingId(null)
        setForm(emptyForm)
      }
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Delete failed')
    }
  }

  return (
    <div className="app-shell">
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

      <div className="layout">
        <section className="panel">
          <h2>{editingId ? 'Edit task' : 'New task'}</h2>
          <form className="stack" onSubmit={onSubmit}>
            <label>
              Title
              <input
                value={form.title}
                onChange={(e) => setForm((f) => ({ ...f, title: e.target.value }))}
                required
                maxLength={200}
              />
            </label>
            <label>
              Description
              <textarea
                value={form.description}
                onChange={(e) => setForm((f) => ({ ...f, description: e.target.value }))}
                rows={4}
                maxLength={2000}
              />
            </label>
            <label>
              Status
              <select
                value={form.status}
                onChange={(e) => setForm((f) => ({ ...f, status: e.target.value as TaskItemStatus }))}
              >
                {statuses.map((s) => (
                  <option key={s} value={s}>
                    {s}
                  </option>
                ))}
              </select>
            </label>
            <label>
              Due date
              <input
                type="date"
                value={form.dueDate}
                onChange={(e) => setForm((f) => ({ ...f, dueDate: e.target.value }))}
              />
            </label>
            <div className="row">
              <button type="submit">{editingId ? 'Update' : 'Create'}</button>
              {editingId && (
                <button
                  type="button"
                  className="ghost"
                  onClick={() => {
                    setEditingId(null)
                    setForm(emptyForm)
                  }}
                >
                  Cancel
                </button>
              )}
            </div>
          </form>
        </section>

        <section className="panel">
          <h2>List</h2>
          {error && <p className="error">{error}</p>}
          {loading ? (
            <p className="muted">Loading…</p>
          ) : tasks.length === 0 ? (
            <p className="muted">No tasks yet. Create your first one.</p>
          ) : (
            <ul className="task-list">
              {tasks.map((task) => (
                <li key={task.id} className="task-item">
                  <div>
                    <div className="task-title-row">
                      <strong>{task.title}</strong>
                      <span className={`badge status-${task.status}`}>{task.status}</span>
                    </div>
                    {task.description && <p className="muted">{task.description}</p>}
                    {task.dueDate && (
                      <p className="meta">Due {new Date(task.dueDate).toLocaleDateString()}</p>
                    )}
                  </div>
                  <div className="row">
                    <button type="button" className="ghost" onClick={() => startEdit(task)}>
                      Edit
                    </button>
                    <button type="button" className="danger" onClick={() => void removeTask(task.id)}>
                      Delete
                    </button>
                  </div>
                </li>
              ))}
            </ul>
          )}
        </section>
      </div>
    </div>
  )
}
