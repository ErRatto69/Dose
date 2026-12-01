namespace Dose.Domain.ValueObjects;

public record TasteProfile(
    short Sweet,
    short Sour,
    short Bitter,
    short Boozy,
    short Refreshing)
{
    public static TasteProfile Default { get; } = new(20, 20, 15, 30, 30);

    public static TasteProfile Clamp(int sweet, int sour, int bitter, int boozy, int refreshing) =>
        new(
            (short)Math.Clamp(sweet, 0, 100),
            (short)Math.Clamp(sour, 0, 100),
            (short)Math.Clamp(bitter, 0, 100),
            (short)Math.Clamp(boozy, 0, 100),
            (short)Math.Clamp(refreshing, 0, 100));
}
