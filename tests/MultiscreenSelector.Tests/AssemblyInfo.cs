// Screen.WorkingArea caches are not thread-safe: test classes touching Screen must not run in parallel.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
