using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dose.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTasteRadarAndPreparationStyle : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<short>(
                name: "TasteBitter",
                table: "reviews",
                type: "smallint",
                nullable: true);

            migrationBuilder.AddColumn<short>(
                name: "TasteBoozy",
                table: "reviews",
                type: "smallint",
                nullable: true);

            migrationBuilder.AddColumn<short>(
                name: "TasteRefreshing",
                table: "reviews",
                type: "smallint",
                nullable: true);

            migrationBuilder.AddColumn<short>(
                name: "TasteSour",
                table: "reviews",
                type: "smallint",
                nullable: true);

            migrationBuilder.AddColumn<short>(
                name: "TasteSweet",
                table: "reviews",
                type: "smallint",
                nullable: true);

            migrationBuilder.AddColumn<short>(
                name: "TasteBitterness",
                table: "ingredients",
                type: "smallint",
                nullable: false,
                defaultValue: (short)0);

            migrationBuilder.AddColumn<short>(
                name: "TasteFreshness",
                table: "ingredients",
                type: "smallint",
                nullable: false,
                defaultValue: (short)0);

            migrationBuilder.AddColumn<short>(
                name: "TasteSourness",
                table: "ingredients",
                type: "smallint",
                nullable: false,
                defaultValue: (short)0);

            migrationBuilder.AddColumn<short>(
                name: "TasteSweetness",
                table: "ingredients",
                type: "smallint",
                nullable: false,
                defaultValue: (short)0);

            migrationBuilder.AddColumn<string>(
                name: "PreparationStyle",
                table: "drinks",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Built");

            migrationBuilder.AddColumn<short>(
                name: "TasteBitter",
                table: "drinks",
                type: "smallint",
                nullable: false,
                defaultValue: (short)15);

            migrationBuilder.AddColumn<short>(
                name: "TasteBoozy",
                table: "drinks",
                type: "smallint",
                nullable: false,
                defaultValue: (short)30);

            migrationBuilder.AddColumn<int>(
                name: "TasteRatingCount",
                table: "drinks",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<short>(
                name: "TasteRefreshing",
                table: "drinks",
                type: "smallint",
                nullable: false,
                defaultValue: (short)30);

            migrationBuilder.AddColumn<short>(
                name: "TasteSour",
                table: "drinks",
                type: "smallint",
                nullable: false,
                defaultValue: (short)20);

            migrationBuilder.AddColumn<short>(
                name: "TasteSweet",
                table: "drinks",
                type: "smallint",
                nullable: false,
                defaultValue: (short)20);

            migrationBuilder.Sql("""
                UPDATE ingredients
                SET
                    "TasteSweetness" = CASE
                        WHEN "Category" = 'Syrup' THEN 90
                        WHEN "Category" = 'Liqueur' THEN 65
                        WHEN LOWER("Name" || ' ' || COALESCE("Flavor", '')) ~ '(cola|grenadine|honey|cream|pineapple|cranberry|orange)' THEN 70
                        WHEN "Category" = 'Mixer' THEN 40
                        WHEN "Category" = 'Wine' THEN 35
                        ELSE 10
                    END,
                    "TasteSourness" = CASE
                        WHEN LOWER("Name" || ' ' || "SubCategory" || ' ' || COALESCE("Flavor", '')) ~ '(lemon|lime|citrus|sour|grapefruit)' THEN 85
                        ELSE 5
                    END,
                    "TasteBitterness" = CASE
                        WHEN LOWER("Name" || ' ' || "SubCategory" || ' ' || COALESCE("Flavor", '')) ~ '(bitter|campari|aperol|amaro|fernet|vermouth|tonic|espresso|coffee)' THEN 80
                        ELSE 10
                    END,
                    "TasteFreshness" = CASE
                        WHEN "Category" IN ('Mixer', 'Garnish') OR LOWER("Name" || ' ' || "SubCategory" || ' ' || COALESCE("Flavor", '')) ~ '(mint|soda|tonic|cucumber|ginger)' THEN 80
                        ELSE 20
                    END;

                UPDATE drinks d
                SET
                    "TasteSweet" = COALESCE(agg.sweet, 20),
                    "TasteSour" = COALESCE(agg.sour, 20),
                    "TasteBitter" = COALESCE(agg.bitter, 15),
                    "TasteRefreshing" = COALESCE(agg.fresh, 30),
                    "TasteBoozy" = LEAST(100, GREATEST(0, ROUND((d."CachedAbv" / 35.0) * 100.0)))::smallint
                FROM (
                    SELECT
                        di."DrinkId",
                        ROUND(SUM(i."TasteSweetness" * di."AmountCl") / NULLIF(SUM(di."AmountCl"), 0))::smallint AS sweet,
                        ROUND(SUM(i."TasteSourness" * di."AmountCl") / NULLIF(SUM(di."AmountCl"), 0))::smallint AS sour,
                        ROUND(SUM(i."TasteBitterness" * di."AmountCl") / NULLIF(SUM(di."AmountCl"), 0))::smallint AS bitter,
                        ROUND(SUM(i."TasteFreshness" * di."AmountCl") / NULLIF(SUM(di."AmountCl"), 0))::smallint AS fresh
                    FROM drink_ingredients di
                    JOIN ingredients i ON i."Id" = di."IngredientId"
                    WHERE di."AmountCl" > 0
                    GROUP BY di."DrinkId"
                ) agg
                WHERE d."Id" = agg."DrinkId";
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TasteBitter",
                table: "reviews");

            migrationBuilder.DropColumn(
                name: "TasteBoozy",
                table: "reviews");

            migrationBuilder.DropColumn(
                name: "TasteRefreshing",
                table: "reviews");

            migrationBuilder.DropColumn(
                name: "TasteSour",
                table: "reviews");

            migrationBuilder.DropColumn(
                name: "TasteSweet",
                table: "reviews");

            migrationBuilder.DropColumn(
                name: "TasteBitterness",
                table: "ingredients");

            migrationBuilder.DropColumn(
                name: "TasteFreshness",
                table: "ingredients");

            migrationBuilder.DropColumn(
                name: "TasteSourness",
                table: "ingredients");

            migrationBuilder.DropColumn(
                name: "TasteSweetness",
                table: "ingredients");

            migrationBuilder.DropColumn(
                name: "PreparationStyle",
                table: "drinks");

            migrationBuilder.DropColumn(
                name: "TasteBitter",
                table: "drinks");

            migrationBuilder.DropColumn(
                name: "TasteBoozy",
                table: "drinks");

            migrationBuilder.DropColumn(
                name: "TasteRatingCount",
                table: "drinks");

            migrationBuilder.DropColumn(
                name: "TasteRefreshing",
                table: "drinks");

            migrationBuilder.DropColumn(
                name: "TasteSour",
                table: "drinks");

            migrationBuilder.DropColumn(
                name: "TasteSweet",
                table: "drinks");
        }
    }
}
