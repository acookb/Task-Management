# User story (informal)

## Persona

Alex is a freelance developer who juggles client work and interview prep. They need a simple place to track personal tasks without sharing them with anyone else.

## Story

> As a registered user, I want to create, view, update, and delete my own tasks (title, description, status, due date) so that I can manage my work privately and pick up where I left off after logging back in.

## Acceptance criteria

1. An anonymous visitor can **register** (username, email, password) and **log in**.
2. After login, the user only sees **their own** tasks.
3. The user can **create** a task with title (required), optional description, status (`Todo` | `InProgress` | `Done`), and optional due date.
4. The user can **update** any field of an owned task and **delete** it (hard delete).
5. Requesting another user's task by id returns **404** (no existence leak).
6. Demo users are seeded (`demo` / `Password1!`) so the flow is showable without setup gymnastics.

## Out of scope (for this exercise)

- Sharing, teams, or roles
- Soft delete / recycle bin
- Notifications or calendar sync
