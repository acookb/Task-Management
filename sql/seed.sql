-- Seed users password: Password1!
INSERT OR IGNORE INTO Users (Id, Username, PasswordHash, Email, CreatedAt)
VALUES (
    '11111111111111111111111111111111',
    'demo',
    '$2a$11$QOy1f5e0P4TMy2edu9y3BelCPxUI0XBTSORhm/bbwfPmdR2Yw/EjW',
    'demo@example.com',
    '2026-01-01T00:00:00.0000000Z'
);

INSERT OR IGNORE INTO Users (Id, Username, PasswordHash, Email, CreatedAt)
VALUES (
    '22222222222222222222222222222222',
    'alice',
    '$2a$11$QOy1f5e0P4TMy2edu9y3BelCPxUI0XBTSORhm/bbwfPmdR2Yw/EjW',
    'alice@example.com',
    '2026-01-02T00:00:00.0000000Z'
);

INSERT OR IGNORE INTO Tasks (Id, UserId, Title, Description, Status, DueDate, CreatedAt, UpdatedAt)
VALUES (
    'aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa',
    '11111111111111111111111111111111',
    'Prepare demo',
    'Walk through the Task Management API',
    'Todo',
    '2026-12-31T00:00:00.0000000Z',
    '2026-01-03T00:00:00.0000000Z',
    '2026-01-03T00:00:00.0000000Z'
);

INSERT OR IGNORE INTO Tasks (Id, UserId, Title, Description, Status, DueDate, CreatedAt, UpdatedAt)
VALUES (
    'bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb',
    '11111111111111111111111111111111',
    'Write unit tests',
    'Cover auth and task ownership',
    'InProgress',
    NULL,
    '2026-01-03T00:00:00.0000000Z',
    '2026-01-04T00:00:00.0000000Z'
);

INSERT OR IGNORE INTO Tasks (Id, UserId, Title, Description, Status, DueDate, CreatedAt, UpdatedAt)
VALUES (
    'cccccccccccccccccccccccccccccccc',
    '22222222222222222222222222222222',
    'Alice private task',
    'Should not be visible to demo user',
    'Done',
    NULL,
    '2026-01-05T00:00:00.0000000Z',
    '2026-01-05T00:00:00.0000000Z'
);
