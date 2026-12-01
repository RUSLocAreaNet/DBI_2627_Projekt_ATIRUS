using Xunit;

// All tests use the same two database containers → never run in parallel.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
