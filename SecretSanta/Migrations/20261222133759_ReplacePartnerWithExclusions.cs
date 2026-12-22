using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SecretSanta.Migrations
{
    /// <inheritdoc />
    public partial class ReplacePartnerWithExclusions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ParticipantExclusions",
                columns: table => new
                {
                    FirstParticipantId = table.Column<int>(type: "int", nullable: false),
                    SecondParticipantId = table.Column<int>(type: "int", nullable: false),
                    EventId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ParticipantExclusions", x => new { x.FirstParticipantId, x.SecondParticipantId });
                    table.CheckConstraint("CK_ParticipantExclusions_Order", "[FirstParticipantId] < [SecondParticipantId]");
                    table.ForeignKey(
                        name: "FK_ParticipantExclusions_Events_EventId",
                        column: x => x.EventId,
                        principalTable: "Events",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ParticipantExclusions_Participants_FirstParticipantId",
                        column: x => x.FirstParticipantId,
                        principalTable: "Participants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ParticipantExclusions_Participants_SecondParticipantId",
                        column: x => x.SecondParticipantId,
                        principalTable: "Participants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ParticipantExclusions_EventId",
                table: "ParticipantExclusions",
                column: "EventId");

            migrationBuilder.CreateIndex(
                name: "IX_ParticipantExclusions_SecondParticipantId",
                table: "ParticipantExclusions",
                column: "SecondParticipantId");

            // Keep existing couples: store each pair once, lower id first.
            migrationBuilder.Sql(@"
INSERT INTO [ParticipantExclusions] ([FirstParticipantId], [SecondParticipantId], [EventId])
SELECT DISTINCT
    CASE WHEN p.[Id] < q.[Id] THEN p.[Id] ELSE q.[Id] END,
    CASE WHEN p.[Id] < q.[Id] THEN q.[Id] ELSE p.[Id] END,
    p.[EventId]
FROM [Participants] AS p
INNER JOIN [Participants] AS q ON q.[Id] = p.[PartnerId]
WHERE p.[Id] <> q.[Id] AND p.[EventId] = q.[EventId];");

            migrationBuilder.DropForeignKey(
                name: "FK_Participants_Participants_PartnerId",
                table: "Participants");

            migrationBuilder.DropIndex(
                name: "IX_Participants_PartnerId",
                table: "Participants");

            migrationBuilder.DropColumn(
                name: "PartnerId",
                table: "Participants");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PartnerId",
                table: "Participants",
                type: "int",
                nullable: true);

            // A participant can only have one partner, so only pairs where
            // neither person has another restriction can be restored. EXEC delays
            // compilation until PartnerId exists when run as a generated script.
            migrationBuilder.Sql(@"
EXEC(N'
WITH [Links] AS (
    SELECT [FirstParticipantId] AS [Id], [SecondParticipantId] AS [OtherId] FROM [ParticipantExclusions]
    UNION ALL
    SELECT [SecondParticipantId], [FirstParticipantId] FROM [ParticipantExclusions]
),
[Single] AS (
    SELECT [Id], MIN([OtherId]) AS [OtherId] FROM [Links] GROUP BY [Id] HAVING COUNT(*) = 1
)
UPDATE p SET p.[PartnerId] = s.[OtherId]
FROM [Participants] AS p
INNER JOIN [Single] AS s ON s.[Id] = p.[Id]
INNER JOIN [Single] AS o ON o.[Id] = s.[OtherId];');");

            migrationBuilder.DropTable(
                name: "ParticipantExclusions");

            migrationBuilder.CreateIndex(
                name: "IX_Participants_PartnerId",
                table: "Participants",
                column: "PartnerId");

            migrationBuilder.AddForeignKey(
                name: "FK_Participants_Participants_PartnerId",
                table: "Participants",
                column: "PartnerId",
                principalTable: "Participants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
