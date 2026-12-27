using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VisionCareCore.Shared.Infrastructure.Persistence.EFC.Migrations
{
    /// <inheritdoc />
    public partial class FechaDeVencimiento : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // La columna guardaba el texto del OCR. Se pasa a yyyy-MM-dd con las mismas reglas que
            // ExpirationDateParser (solo mes y ano: ultimo dia del mes); lo que no es una fecha queda en NULL.
            migrationBuilder.Sql(@"
UPDATE m SET [ExpirationDate] = CONVERT(nvarchar(10), CASE
    WHEN f.Iso LIKE '[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]' THEN TRY_CONVERT(date, f.Iso, 23)
    WHEN f.Iso LIKE '[0-9][0-9][0-9][0-9]-[0-9][0-9]' THEN EOMONTH(TRY_CONVERT(date, f.Iso + '-01', 23))
    WHEN f.Barras LIKE '%[0-9]/%[0-9]/[0-9][0-9][0-9][0-9]' THEN TRY_CONVERT(date, f.Barras, 103)
    WHEN f.Barras LIKE '%[0-9]/%[0-9]/[0-9][0-9]' THEN TRY_CONVERT(date, LEFT(f.Barras, LEN(f.Barras) - 2) + '20' + RIGHT(f.Barras, 2), 103)
    WHEN f.Barras LIKE '%[0-9]/[0-9][0-9][0-9][0-9]' THEN EOMONTH(TRY_CONVERT(date, '01/' + f.Barras, 103))
    WHEN f.Barras LIKE '%[0-9]/[0-9][0-9]' THEN EOMONTH(TRY_CONVERT(date, '01/' + LEFT(f.Barras, LEN(f.Barras) - 2) + '20' + RIGHT(f.Barras, 2), 103))
END, 23)
FROM [Medicines] m
CROSS APPLY (SELECT LTRIM(RTRIM(LEFT(m.[ExpirationDate], 50))) AS Iso) t
CROSS APPLY (SELECT t.Iso, REPLACE(REPLACE(t.Iso, '-', '/'), '.', '/') AS Barras) f
WHERE m.[ExpirationDate] IS NOT NULL;");

            migrationBuilder.AlterColumn<DateOnly>(
                name: "ExpirationDate",
                table: "Medicines",
                type: "date",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "ExpirationDate",
                table: "Medicines",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(DateOnly),
                oldType: "date",
                oldNullable: true);
        }
    }
}
