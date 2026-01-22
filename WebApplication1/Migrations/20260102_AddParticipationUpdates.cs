using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Infrastructure;

#nullable disable

namespace WebApplication1.Migrations
{
    [DbContext(typeof(WebApplication1.Data.ApplicationDbContext))]
    [Migration("20260102_AddParticipationUpdates")]
    public partial class AddParticipationUpdates : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Add columns only if they do not already exist to prevent duplicate-column errors
            migrationBuilder.Sql(@"IF COL_LENGTH('dbo.Participations', 'LatestUpdate') IS NULL
BEGIN
    ALTER TABLE dbo.Participations ADD LatestUpdate NVARCHAR(MAX) NULL;
END");

            migrationBuilder.Sql(@"IF COL_LENGTH('dbo.Participations', 'UpdatedAt') IS NULL
BEGIN
    ALTER TABLE dbo.Participations ADD UpdatedAt DATETIME2 NULL;
END");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Drop columns only if they exist
            migrationBuilder.Sql(@"IF COL_LENGTH('dbo.Participations', 'LatestUpdate') IS NOT NULL
BEGIN
    ALTER TABLE dbo.Participations DROP COLUMN LatestUpdate;
END");

            migrationBuilder.Sql(@"IF COL_LENGTH('dbo.Participations', 'UpdatedAt') IS NOT NULL
BEGIN
    ALTER TABLE dbo.Participations DROP COLUMN UpdatedAt;
END");
        }
    }
}
