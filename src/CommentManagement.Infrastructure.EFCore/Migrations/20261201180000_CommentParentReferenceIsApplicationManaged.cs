using CommentManagement.Infrastructure.EFCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CommentManagement.Infrastructure.EFCore.Migrations;

[DbContext(typeof(CommentContext))]
[Migration("20261201180000_CommentParentReferenceIsApplicationManaged")]
public partial class CommentParentReferenceIsApplicationManaged : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // ParentId = 0 is the established representation of a top-level comment.
        // It is therefore an application-managed reference, not a required SQL FK.
        // The self-reference FK in the previous model also introduced an invalid
        // cascade path for SQL Server and prevented creation of a fresh database.
        migrationBuilder.Sql(@"
            IF EXISTS (
                SELECT 1
                FROM sys.foreign_keys
                WHERE name = N'FK_Comments_Comments_ParentId'
                  AND parent_object_id = OBJECT_ID(N'[dbo].[Comments]'))
            BEGIN
                ALTER TABLE [dbo].[Comments]
                    DROP CONSTRAINT [FK_Comments_Comments_ParentId];
            END
            ");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Recreate the legacy constraint only when every stored ParentId points
        // to an existing comment. Root comments with ParentId = 0 are valid data
        // in the new model but incompatible with that legacy FK.
        migrationBuilder.Sql(@"
            IF EXISTS (
                SELECT 1
                FROM [dbo].[Comments] AS child
                WHERE NOT EXISTS (
                    SELECT 1
                    FROM [dbo].[Comments] AS parent
                    WHERE parent.[Id] = child.[ParentId]))
            BEGIN
                ;THROW 51000, 'Cannot restore the legacy Comments self-reference FK while root comments have ParentId = 0 or invalid parent references.', 1;
            END

            IF NOT EXISTS (
                SELECT 1
                FROM sys.foreign_keys
                WHERE name = N'FK_Comments_Comments_ParentId'
                  AND parent_object_id = OBJECT_ID(N'[dbo].[Comments]'))
            BEGIN
                ALTER TABLE [dbo].[Comments]
                ADD CONSTRAINT [FK_Comments_Comments_ParentId]
                    FOREIGN KEY ([ParentId]) REFERENCES [dbo].[Comments]([Id])
                    ON DELETE NO ACTION;
            END
            ");
    }
}
