# Reading the logs (LXC 101)

All four services (prod and ref, backend and Postgres) log through Docker's `journald` driver
into the LXC's persistent journal (`/var/log/journal`). The logs survive deploys and LXC
restarts; they are lost only with the LXC itself. Old entries are dropped automatically when the
journal reaches its size limit.

| Tag | Service |
|---|---|
| `gimisapp-prod/backend-prod` | prod API |
| `gimisapp-prod/postgres-prod` | prod database |
| `gimisapp-ref/backend-ref` | ref API |
| `gimisapp-ref/postgres-ref` | ref database |

## Getting there

```bash
ssh proxmox
pct exec 101 -- bash
```

## Commands

```bash
# Follow live (Ctrl-C to stop)
journalctl -t gimisapp-prod/backend-prod -f

# The time a user says something went wrong
journalctl -t gimisapp-prod/backend-prod --since "2027-01-13 12:30" --until "2027-01-13 13:30"

# Errors only, with 15 lines of context (the stack trace)
journalctl -t gimisapp-prod/backend-prod --since today | grep -A 15 "fail:"

# The old way still works
docker compose -p prod logs --since 1h
```

**Time zone:** LXC 101 runs on UTC. "2 pm" from a teacher in Hungary is 13:00 UTC in winter
and 12:00 UTC in summer.

## What a failure looks like

The global `ExceptionMiddleware` logs every unhandled exception at `fail:` level with its stack
trace, one journal entry per line:

```
Jan 13 13:02:11 gimisapp-prod gimisapp-prod/backend-prod[812]: fail: Workspace.Backend.Middlewares.ExceptionMiddleware[0]
Jan 13 13:02:11 gimisapp-prod gimisapp-prod/backend-prod[812]:       Student with id 42 not found
Jan 13 13:02:11 gimisapp-prod gimisapp-prod/backend-prod[812]:       Workspace.Backend.Exceptions.NotFoundException: ...
```

Errors that happen only in the browser (no API call) do not reach this log.

## From a user's report to the log line

Ask the user for three things: what they were trying to do (which competition, which student),
what the screen said (a screenshot), and roughly when. The time narrows the journal, the
screenshot and the names find the line; reproduce on ref with test data.
