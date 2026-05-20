# Coding Order

1. Add network model records.
2. Add default network plan.
3. Add packet queue simulator.
4. Add NAT, host-only, and isolated egress policies.
5. Add port forward conflict detection.
6. Add network health checks.
7. Add network schema and sample config.
8. Add harness commands:
   - `network-plan`
   - `network-schema-check`
   - `network-smoke`
   - `network-event-sample`
9. Implement guest-visible virtio-net queue research.
10. Add DHCP prototype.
11. Add DNS forwarding prototype.
12. Add NAT adapter prototype.
13. Add host-only adapter prototype.
14. Add isolated lab switch.
15. Wire to real VM exits behind a gated Linux networking smoke command.

Current Phase 12 covers items 1 through 8.

