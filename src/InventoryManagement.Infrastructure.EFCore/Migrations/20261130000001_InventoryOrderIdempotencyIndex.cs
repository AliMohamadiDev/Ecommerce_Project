using InventoryManagement.Infrastructure.EFCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace InventoryManagement.Infrastructure.EFCore.Migrations;

[DbContext(typeof(InventoryContext))]
[Migration("20261130000001_InventoryOrderIdempotencyIndex")]
public partial class InventoryOrderIdempotencyIndex : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(@"
IF EXISTS
(
    SELECT 1
    FROM [dbo].[InventoryOperations]
    WHERE [OrderId] > 0
    GROUP BY [InventoryId], [OrderId]
    HAVING COUNT(*) > 1
)
    THROW 51001, 'Duplicate inventory operations exist for the same order. Reconcile inventory history before applying this migration.', 1;

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE [name] = 'IX_InventoryOperations_InventoryId_OrderId'
      AND [object_id] = OBJECT_ID('[dbo].[InventoryOperations]')
)
    CREATE UNIQUE INDEX [IX_InventoryOperations_InventoryId_OrderId]
    ON [dbo].[InventoryOperations] ([InventoryId], [OrderId])
    WHERE [OrderId] > 0;
");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(@"
IF EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE [name] = 'IX_InventoryOperations_InventoryId_OrderId'
      AND [object_id] = OBJECT_ID('[dbo].[InventoryOperations]')
)
    DROP INDEX [IX_InventoryOperations_InventoryId_OrderId] ON [dbo].[InventoryOperations];
");
    }
}
