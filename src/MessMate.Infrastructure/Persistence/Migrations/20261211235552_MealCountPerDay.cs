using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MessMate.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class MealCountPerDay : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "GuestMeals",
                table: "MealEntries",
                newName: "Count");

            // Keep existing entries' meals: the new count is breakfast + lunch + dinner + guests.
            migrationBuilder.Sql(
                "UPDATE [MealEntries] SET [Count] = [Count] + CAST([Breakfast] AS int) + CAST([Lunch] AS int) + CAST([Dinner] AS int);");

            migrationBuilder.DropColumn(
                name: "Breakfast",
                table: "MealEntries");

            migrationBuilder.DropColumn(
                name: "Dinner",
                table: "MealEntries");

            migrationBuilder.DropColumn(
                name: "Lunch",
                table: "MealEntries");

            migrationBuilder.AddColumn<int>(
                name: "AutoMealsPerDay",
                table: "Messes",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AutoMealsPerDay",
                table: "Messes");

            migrationBuilder.RenameColumn(
                name: "Count",
                table: "MealEntries",
                newName: "GuestMeals");

            migrationBuilder.AddColumn<bool>(
                name: "Breakfast",
                table: "MealEntries",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "Dinner",
                table: "MealEntries",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "Lunch",
                table: "MealEntries",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }
    }
}
