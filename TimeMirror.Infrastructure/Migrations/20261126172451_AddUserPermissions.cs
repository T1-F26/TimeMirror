using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TimeMirror.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddUserPermissions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Create the UserPermissions table if missing
            migrationBuilder.Sql(@"
                IF OBJECT_ID(N'dbo.UserPermissions', N'U') IS NULL
                BEGIN
                    CREATE TABLE dbo.UserPermissions
                    (
                        PermissionID INT IDENTITY(1,1) NOT NULL,
                        UserID INT NOT NULL,
                        PermissionType NVARCHAR(50) NOT NULL,
                        IsGranted BIT NOT NULL DEFAULT (0),

                        CONSTRAINT PK_UserPermissions
                            PRIMARY KEY (PermissionID),

                        CONSTRAINT FK_UserPermissions_Users_UserID
                            FOREIGN KEY (UserID)
                            REFERENCES dbo.Users (UserID)
                            ON DELETE CASCADE
                    );

                    CREATE UNIQUE INDEX
                        IX_UserPermissions_UserID_PermissionType
                    ON dbo.UserPermissions
                    (
                        UserID,
                        PermissionType
                    );
                END;
            ");

            migrationBuilder.Sql(@"
        INSERT INTO UserPermissions
        (
            UserID,
            PermissionType,
            IsGranted
        )
        SELECT
            u.UserID,
            'ActivityTracking',
            0
        FROM Users u
        WHERE NOT EXISTS
        (
            SELECT 1
            FROM UserPermissions p
            WHERE p.UserID = u.UserID
            AND p.PermissionType = 'ActivityTracking'
        );
    ");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Preserve user permission records and consent decisions.
        }
    }
}
