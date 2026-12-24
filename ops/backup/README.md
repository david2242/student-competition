# Offsite backup (LXC 101)

Every night `gimisapp-backup.timer` runs `gimisapp-backup.sh` as root on LXC 101. It saves
what git and the pipeline cannot rebuild, and nothing else:

| What | How | Why this way |
|---|---|---|
| Prod Postgres | `pg_dump --format=custom` | consistent while the app writes |
| n8n database | `sqlite3 .backup` | a plain copy of a live SQLite file can be torn |
| n8n `config` | copy | holds the key n8n encrypts stored credentials with |
| `.env.prod` | copy | database password and admin seed |

The staging folder `/var/backups/gimisapp` goes to the Hetzner Storage Box through Kopia:
encrypted on LXC 101, deduplicated, over SFTP to a sub-account of its own. The ref stack is
not backed up: it holds test data only.

Second line of defence: the Storage Box takes its own snapshot every day at 05:00 (10 kept),
which cannot be deleted from LXC 101.

Gatus (group `Backup`, endpoint `gimisapp`) gets the outcome of every run and turns red when no
success has arrived for 26 hours, whatever the cause, a dead timer included.

## Install (once, by hand, root on LXC 101)

Values below in `<>` come from the Hetzner Console and the password manager; none of them go
into git.

1. **Kopia** from its signed apt repository:

   ```bash
   curl -fsSL https://kopia.io/signing-key | gpg --dearmor -o /etc/apt/keyrings/kopia-keyring.gpg
   echo "deb [signed-by=/etc/apt/keyrings/kopia-keyring.gpg] http://packages.kopia.io/apt/ stable main" \
     > /etc/apt/sources.list.d/kopia.list
   apt update && apt install -y kopia
   ```

2. **SSH key** for the sub-account. The private key never leaves LXC 101.

   ```bash
   ssh-keygen -t ed25519 -f /root/.ssh/gimisapp_backup -N "" -C "gimisapp-backup@lxc101"
   cat /root/.ssh/gimisapp_backup.pub | \
     ssh -p 23 <sub-account>@<sub-account>.your-storagebox.de install-ssh-key
   ```

   The second command asks for the sub-account's password once. Accept the host key only
   after comparing its fingerprint with the list below.

   Hetzner publishes the Storage Box host keys under "SSH host keys" at
   https://docs.hetzner.com/storage/storage-box/general (checked 2026-12-24):

   ```
   SHA256:XqONwb1S0zuj5A1CDxpOSuD2hnAArV1A3wKY7Z3sdgM (ED25519)
   SHA256:EMlfI8GsRIfpVkoW1H2u0zYVpFGKkIMKHFZIRkf2ioI (RSA)
   SHA256:oDHZqKXnoMtgvPBjjC57pcuFez28roaEuFcfwyg8O5c (ECDSA)
   ```

3. **Host key and remote path.** Kopia needs a known_hosts file of its own and a path:

   ```bash
   ssh-keyscan -p 23 <sub-account>.your-storagebox.de > /root/.ssh/storagebox_known_hosts
   ssh-keygen -lf /root/.ssh/storagebox_known_hosts
   ```

   `ssh-keyscan` only fetches the keys, it checks nothing: every line `ssh-keygen -lf` prints
   must be in the list in step 2. Stop if one is not.

   Keep all key types in the file, not just ED25519. Kopia's SSH client (Go) asks for a host
   key type in its own order, unlike OpenSSH, which asks for one it already knows. When the
   host is in the file but not with the type it got, it fails with
   `knownhosts: key mismatch`.

   ```bash
   echo pwd | sftp -P 23 -i /root/.ssh/gimisapp_backup \
     -o UserKnownHostsFile=/root/.ssh/storagebox_known_hosts \
     <sub-account>@<sub-account>.your-storagebox.de
   ```

   The repository goes into `<pwd>/kopia`.

4. **Repository.** Kopia asks for the repository password: the one in the password manager
   (and on paper). Without it the backup cannot be read, by anyone.

   ```bash
   kopia repository create sftp \
     --host <sub-account>.your-storagebox.de --port 23 --username <sub-account> \
     --keyfile /root/.ssh/gimisapp_backup \
     --known-hosts /root/.ssh/storagebox_known_hosts \
     --path <pwd>/kopia

   kopia policy set --global \
     --keep-latest 0 --keep-hourly 0 \
     --keep-daily 7 --keep-weekly 4 --keep-monthly 12 --keep-annual 0
   ```

5. **Gatus settings** in `/etc/gimisapp-backup.env` (mode 600):

   ```bash
   GATUS_URL=http://status.home.arpa/api/v1/endpoints/backup_gimisapp/external
   GATUS_TOKEN=<token from the homelab monitoring .env>
   ```

   `http`, not `https`: Caddy serves `status.home.arpa` over plain HTTP only. The script
   reports with `curl ... || true`, so a wrong URL does not fail the backup; Gatus just gets
   nothing and raises a false alarm after 26 hours. Check that LXC 101 resolves the name
   (`getent hosts status.home.arpa`); the Proxmox host itself does not use AdGuard and
   does not.

6. **Script and timer:**

   ```bash
   install -m 700 gimisapp-backup.sh /usr/local/sbin/
   install -m 644 gimisapp-backup.service gimisapp-backup.timer /etc/systemd/system/
   systemctl daemon-reload
   systemctl enable --now gimisapp-backup.timer
   systemctl start gimisapp-backup.service      # first run now, not tonight
   journalctl -u gimisapp-backup.service -n 50
   kopia snapshot list
   ```

   LXC 101 was installed on 2026-12-24 from the unit before it had `Environment=HOME=/root`;
   the drop-in `/etc/systemd/system/gimisapp-backup.service.d/home.conf` sets it there. It
   can go once the unit above is installed again.

## Restore drill

Run it once the prod database holds real data, then after any change to this setup. Nothing
here touches the running stacks.

```bash
# 1. Latest snapshot into a scratch folder.
kopia snapshot list /var/backups/gimisapp
kopia restore <snapshot-id> /root/restore-check

# 2. Load the dump into a throwaway Postgres, with no published port.
docker run -d --rm --name restore-check -e POSTGRES_PASSWORD=check postgres:16
sleep 5
docker exec -i restore-check createdb -U postgres check
docker exec -i restore-check pg_restore -U postgres -d check --no-owner \
  < /root/restore-check/prod.dump
docker exec restore-check psql -U postgres -d check -c \
  'select count(*) from "Students"; select count(*) from "Competitions";'

# 3. Compare the counts with prod, then clean up.
docker stop restore-check
rm -rf /root/restore-check
```

The n8n part is checked by opening the restored `n8n.sqlite` with `sqlite3` and running
`pragma integrity_check;` (answer: `ok`).

Write the date and the counts into the infra notes (`proxmox/gimisapp-infra.md`).
