namespace LiftAndShift.Core.Lifts;

/// <summary>
/// The one fixed equipment profile every Family Member trains with: a 20kg bar and unlimited pairs of
/// each plate. Not configurable per user.
/// </summary>
public static class Equipment
{
  public const decimal BarKg = 20m;

  /// <summary>Warm-up ladder intermediate loads snap to a multiple of this.</summary>
  public const decimal WarmUpRoundingKg = 5m;

  /// <summary>Available plates (each, per side), heaviest first.</summary>
  public static IReadOnlyList<decimal> PlatesKg { get; } = [25m, 20m, 15m, 10m, 5m, 2.5m, 1.25m];

  /// <summary>
  /// The smallest change in load the plates allow: a pair of the lightest plate. Every Work Weight is a
  /// multiple of this, which is what makes it loadable.
  /// </summary>
  public static decimal SmallestLoadStepKg { get; } = 2 * PlatesKg[^1];

  /// <summary>
  /// The plates to load on each side of the bar for the given total load, chosen greedily from heaviest
  /// to lightest. Throws if the load can't be made exactly: every Warm-up ladder load is loadable by
  /// construction, so that is a bug, not user error.
  /// </summary>
  public static IReadOnlyList<decimal> PlatesPerSide(decimal loadKg)
  {
    var remainingPerSide = (loadKg - BarKg) / 2;
    if (remainingPerSide < 0)
    {
      throw new InvalidOperationException($"{loadKg}kg is lighter than the {BarKg}kg bar.");
    }

    var plates = new List<decimal>();
    foreach (var plate in PlatesKg)
    {
      while (remainingPerSide >= plate)
      {
        plates.Add(plate);
        remainingPerSide -= plate;
      }
    }

    if (remainingPerSide != 0)
    {
      throw new InvalidOperationException($"{loadKg}kg can't be loaded exactly with the available plates.");
    }

    return plates;
  }
}
