using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DisasterAlleviationFoundation.Migrations
{
    /// <inheritdoc />
    public partial class AddVolunteerAdditionalNotes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_MediaUploads_Users_UploadedByUserId",
                table: "MediaUploads");

            migrationBuilder.DropForeignKey(
                name: "FK_ResourceAllocations_Users_AllocatedByUserId",
                table: "ResourceAllocations");

            migrationBuilder.DropIndex(
                name: "IX_ResourceAllocations_AllocatedByUserId",
                table: "ResourceAllocations");

            migrationBuilder.DropIndex(
                name: "IX_MediaUploads_UploadedByUserId",
                table: "MediaUploads");

            migrationBuilder.AddColumn<string>(
                name: "AdditionalNotes",
                table: "Volunteers",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "AllocatedById",
                table: "ResourceAllocations",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "UploadedById",
                table: "MediaUploads",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AlterColumn<string>(
                name: "PaymentReference",
                table: "Donations",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200);

            migrationBuilder.CreateIndex(
                name: "IX_ResourceAllocations_AllocatedById",
                table: "ResourceAllocations",
                column: "AllocatedById");

            migrationBuilder.CreateIndex(
                name: "IX_MediaUploads_UploadedById",
                table: "MediaUploads",
                column: "UploadedById");

            migrationBuilder.AddForeignKey(
                name: "FK_MediaUploads_Users_UploadedById",
                table: "MediaUploads",
                column: "UploadedById",
                principalTable: "Users",
                principalColumn: "UserId",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ResourceAllocations_Users_AllocatedById",
                table: "ResourceAllocations",
                column: "AllocatedById",
                principalTable: "Users",
                principalColumn: "UserId",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_MediaUploads_Users_UploadedById",
                table: "MediaUploads");

            migrationBuilder.DropForeignKey(
                name: "FK_ResourceAllocations_Users_AllocatedById",
                table: "ResourceAllocations");

            migrationBuilder.DropIndex(
                name: "IX_ResourceAllocations_AllocatedById",
                table: "ResourceAllocations");

            migrationBuilder.DropIndex(
                name: "IX_MediaUploads_UploadedById",
                table: "MediaUploads");

            migrationBuilder.DropColumn(
                name: "AdditionalNotes",
                table: "Volunteers");

            migrationBuilder.DropColumn(
                name: "AllocatedById",
                table: "ResourceAllocations");

            migrationBuilder.DropColumn(
                name: "UploadedById",
                table: "MediaUploads");

            migrationBuilder.AlterColumn<string>(
                name: "PaymentReference",
                table: "Donations",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200,
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ResourceAllocations_AllocatedByUserId",
                table: "ResourceAllocations",
                column: "AllocatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_MediaUploads_UploadedByUserId",
                table: "MediaUploads",
                column: "UploadedByUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_MediaUploads_Users_UploadedByUserId",
                table: "MediaUploads",
                column: "UploadedByUserId",
                principalTable: "Users",
                principalColumn: "UserId",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ResourceAllocations_Users_AllocatedByUserId",
                table: "ResourceAllocations",
                column: "AllocatedByUserId",
                principalTable: "Users",
                principalColumn: "UserId",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
