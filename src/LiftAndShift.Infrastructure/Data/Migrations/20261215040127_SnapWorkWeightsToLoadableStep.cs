using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LiftAndShift.Infrastructure.Data.Migrations
{
    /// <summary>
    /// Data-only migration. The old deload floored to a whole kg (30kg became 27kg), which can't be put on
    /// a bar: the smallest plate pair is 2 x 1.25kg = 2.5kg. This snaps every stored Work Weight that isn't
    /// a multiple of 2.5kg down to the next multiple, never below the lift's opening weight (20kg, or 70kg
    /// for Deadlift), to match the new deload rule. Rows that are already loadable are left alone, as are
    /// ConsecutiveFailures and all logged session history.
    /// </summary>
    public partial class SnapWorkWeightsToLoadableStep : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // "Lift" is the Lift smart-enum value: 4 = Deadlift, every other lift opens at 20kg.
            migrationBuilder.Sql("""
                UPDATE "WorkWeights"
                SET "WeightKg" = GREATEST(
                    CASE WHEN "Lift" = 4 THEN 70 ELSE 20 END,
                    FLOOR("WeightKg" / 2.5) * 2.5)
                WHERE MOD("WeightKg", 2.5) <> 0;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Nothing to undo: the original unloadable weights can't be recovered, and restoring them
            // would only reintroduce the bug.
        }
    }
}
