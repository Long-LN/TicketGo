using Xunit;

// Show and Partner use the existing static Config.configuration; isolate configuration modes between cases.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
