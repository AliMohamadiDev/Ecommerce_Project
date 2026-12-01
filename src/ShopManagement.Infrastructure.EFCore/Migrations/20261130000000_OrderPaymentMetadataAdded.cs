using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using ShopManagement.Infrastructure.EFCore;

namespace ShopManagement.Infrastructure.EFCore.Migrations;

[DbContext(typeof(ShopContext))]
[Migration("20261130000000_OrderPaymentMetadataAdded")]
public partial class OrderPaymentMetadataAdded : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(@"
IF COL_LENGTH('dbo.Orders', 'PaymentMethod') IS NULL
BEGIN
    ALTER TABLE [dbo].[Orders]
    ADD [PaymentMethod] int NOT NULL
        CONSTRAINT [DF_Orders_PaymentMethod] DEFAULT (1);
END;

IF COL_LENGTH('dbo.Orders', 'PaymentAuthority') IS NULL
BEGIN
    ALTER TABLE [dbo].[Orders]
    ADD [PaymentAuthority] nvarchar(128) NULL;
END;
");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // PaymentMethod may have existed before this migration on some deployments.
        // Keep it on rollback to avoid dropping potentially pre-existing order data.
        migrationBuilder.Sql(@"
IF COL_LENGTH('dbo.Orders', 'PaymentAuthority') IS NOT NULL
    ALTER TABLE [dbo].[Orders] DROP COLUMN [PaymentAuthority];
");
    }
}
