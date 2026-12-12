using BO.Core.Persistence;
using BO.Core.Persistence.BogDb;

namespace BO.Tests;

public sealed class BogDbGraphStoreTests
{
    // BogDB 2.x rejects DDL inside an explicit transaction, so EnsureSchemaAsync
    // must create each table on its own. This exercises the real on-disk store.
    [Fact]
    public async Task EnsureSchema_WritesAndReopenPreserveNodesAndEdges()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), "bo-cli-bogdb-" + Guid.NewGuid().ToString("N"));
        try
        {
            using (var store = new BogDbGraphStore(new BogDbStorageOptions(dbPath)))
            {
                await store.EnsureSchemaAsync(GraphStoreSchemas.BoV01);
                await store.ApplyWriteBatchAsync(new GraphWriteBatch(
                    [
                        new GraphNodeRecord("repo:1", "Repo", new Dictionary<string, object?> { ["id"] = "repo:1" }),
                        new GraphNodeRecord("module:1", "Module", new Dictionary<string, object?> { ["id"] = "module:1" })
                    ],
                    [
                        new GraphEdgeRecord("edge:1", "CONTAINS_MODULE", "repo:1", "module:1",
                            new Dictionary<string, object?> { ["id"] = "edge:1" })
                    ]));
            }

            using (var store = new BogDbGraphStore(new BogDbStorageOptions(dbPath)))
            {
                // A second run over existing tables is a no-op.
                await store.EnsureSchemaAsync(GraphStoreSchemas.BoV01);

                var node = await store.GetNodeByIdAsync("module:1");
                Assert.NotNull(node);
                Assert.Equal("Module", node!.Label);

                var edges = await store.GetOutgoingEdgesAsync("repo:1", "CONTAINS_MODULE");
                var edge = Assert.Single(edges);
                Assert.Equal("module:1", edge.ToId);
            }
        }
        finally
        {
            try { Directory.Delete(dbPath, recursive: true); } catch (IOException) { }
        }
    }
}
