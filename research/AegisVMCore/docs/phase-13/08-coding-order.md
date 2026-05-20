# Coding Order

1. Add guest tools models.
2. Add default guest tools plan.
3. Add message sequencer.
4. Add heartbeat monitor.
5. Add shared folder path policy checks.
6. Add clipboard policy checks.
7. Add host-side smoke tests.
8. Add schema and sample config.
9. Add harness commands.
10. Add telemetry event names.
11. Add a Linux guest agent design package.
12. Add a fake channel pair for integration tests.
13. Add a real virtio-serial endpoint after the virtual device layer supports it.
14. Add a tiny Linux guest agent service.
15. Wire guest info, heartbeat, time sync, and graceful shutdown to a Linux boot experiment.

Stop before production UI integration until the custom backend can run the guest and channel reliably.
