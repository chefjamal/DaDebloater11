# Test matrix
## Phase 3
- [x] Match current-user inventory count with Windows. Exercise live package dependencies and desktop enumeration.
- [x] Reject lookalikes, unknown identities, unsupported package states, stale selections, incomplete scans, protected components, dependency conflicts, mixed requests and managed systems.
- [x] Run WPF inventory navigation, filter, selection, review and clear on a PC with optional candidates. Verify archive file hashes.
- [ ] Compare provisioned inventory with Windows in a disposable VM. Exercise restricted policies, offline accounts, different languages, Store changes during a scan and several Windows editions.

## Phase 2 automated checks
- [x] Simulate policy and identity changes, forged, declined, expired and replayed reviews, invalid types, dependencies and conflicting operations.
- [x] Exercise failed backup readback, all nine checkpoint failures, four post-write interruptions, verification failure, cancellation, no-op behavior and drift during apply and rollback.
- [x] Exercise Windows DPAPI, exclusive access, corrupted and reordered records, missing tails, invalid markers, hard links and cross-session substitution.
- [x] Exit a test child with an outstanding intent. Discover and reopen in the parent and restore a reconstructed in-memory target. Real machine settings are untouched.

Record edition, build, architecture, processor topology, GPUs, power state, test version and observed results. Treat unchecked items as pending.
## Read-only preview
- [ ] Standard user startup, no elevation or network prompt. Test 100%, 150% and 200% DPI, keyboard focus, light and dark themes.
- [ ] Scan twice, cancel during a probe, close while scanning, simulate denied reads. Confirm unavailable fields and no stale changes.
- [ ] Compare CPU, GPU driver, RAM, storage, startup registrations, power and security signals with Windows tools.
- [ ] Verify unknown builds, managed devices and unavailable checks skip suggestions. Toggle Expert and search by category and risk.
- [ ] Run on Home, Pro, Enterprise and Education with Intel hybrid and AMD CPUs, integrated and dedicated graphics, laptop AC/battery, desktops and VMs.
## Future writes — authorized disposable snapshot VMs only
- [ ] Baseline boot, login, Start, Search, Windows Update, Microsoft Store and Windows Security.
- [ ] Network connectivity, audio, Bluetooth, printing, sleep, hibernation, GPU drivers and controller support.
- [ ] Steam, Epic, Game Pass, Xbox services, Battle.net, EA, Ubisoft, Riot and anti-cheat compatibility where supported.
- [ ] Reject forbidden operations, untrusted IPC, unsafe paths, reparse points, backup tampering and interrupted writes.
- [ ] Force backup and verification failures. Compare original state after individual and session rollback. Simulate crashes at each journal step.
- [ ] Repeat optimization, reboot, simulate external changes and Windows feature updates. Verify drift detection and recovery.
- [ ] Record repeated baseline and changed workload measurements per PROJECT_SPEC.md.
