using Microsoft.Data.SqlClient;

namespace Pacific.Infrastructure.Tests;

public class ScriptTests
{
    [Fact]
    public async Task Table_scripts_refuse_to_run_in_an_unrelated_database()
    {
        var database = await TestDatabase.CreateUnrelatedAsync();
        try
        {
            Assert.NotEmpty(TestDatabase.Scripts);
            foreach (var script in TestDatabase.Scripts)
            {
                var error = await Assert.ThrowsAsync<SqlException>(() => database.RunScriptAsync(script));
                Assert.Equal(50000, error.Number);
            }
        }
        finally
        {
            await database.DisposeAsync();
        }
    }
}
