# Coding Order

1. Add reliability models and schema.
2. Add profiler sample model.
3. Add VM exit analytics aggregation.
4. Add host resource snapshot collector.
5. Add guest resource report ingestion from guest tools.
6. Add latency sample model and percentile summary.
7. Add watchdog rule evaluator.
8. Add crash report format writer.
9. Add leak detection deltas.
10. Add stress-suite definitions and dry-run runner.
11. Add automated reliability report generator.
12. Wire QEMU-backed app metrics after the research model is stable.
13. Wire AegisVMCore driver/provider metrics only after kernel paths are safe.

Do not add destructive long-run stress loops until reporting and cleanup are boring.
