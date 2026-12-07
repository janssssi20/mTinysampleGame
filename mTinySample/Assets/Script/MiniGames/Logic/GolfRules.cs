using UnityEngine;

// Mini Games > Golf: mTiny is the ball. It drives straight at normal speed
// for as long as the timing bar says (up to 3 seconds) and must stop on the
// FINISH card.
public enum GolfVerdict { Made, TooShort, TooFar, Close, Aim, Edge }

public static class GolfRules
{
    public const float MaxSeconds = 3f;
    public const float Speed = 400f;          // UI units per second
    public const float CardRadius = 80f;      // this close to the card's centre counts as on it

    // How long mTiny must drive to reach a point
    public static float NeedSeconds(Vector2 from, Vector2 to)
    {
        return Vector2.Distance(from, to) / Speed;
    }

    public static Vector2 EndPoint(Vector2 from, float headingDegrees, float seconds)
    {
        float r = headingDegrees * Mathf.Deg2Rad;
        return from + new Vector2(Mathf.Cos(r), Mathf.Sin(r)) * Speed * Mathf.Clamp(seconds, 0f, MaxSeconds);
    }

    public static bool OnCard(Vector2 position, Vector2 card)
    {
        return Vector2.Distance(position, card) <= CardRadius;
    }

    public static GolfVerdict Judge(Vector2 from, Vector2 stoppedAt, Vector2 card, float headingDegrees, bool hitEdge)
    {
        if (OnCard(stoppedAt, card)) return GolfVerdict.Made;
        if (hitEdge) return GolfVerdict.Edge;
        if (Vector2.Distance(stoppedAt, card) < 170f) return GolfVerdict.Close;
        float r = headingDegrees * Mathf.Deg2Rad;
        Vector2 dir = new Vector2(Mathf.Cos(r), Mathf.Sin(r));
        float along = Vector2.Dot(card - from, dir);           // how far down the line the card is
        float lateral = Mathf.Abs(dir.x * (card.y - from.y) - dir.y * (card.x - from.x));
        if (along <= 0f || lateral > CardRadius) return GolfVerdict.Aim;   // not driving at the card
        float went = Vector2.Distance(from, stoppedAt);
        if (went < along - CardRadius) return GolfVerdict.TooShort;
        return GolfVerdict.TooFar;
    }

    public static string Say(GolfVerdict v)
    {
        switch (v)
        {
            case GolfVerdict.TooShort: return "Too short!";
            case GolfVerdict.TooFar: return "Too far!";
            case GolfVerdict.Close: return "So close!";
            case GolfVerdict.Aim: return "Check your aim!";
            case GolfVerdict.Edge: return "Bonk! The edge!";
            default: return "You made it!";
        }
    }

    // A FINISH spot inside the area, within 3 seconds' reach of the start
    public static Vector2 RandomFinish(System.Random rng, Vector2 start, Rect area)
    {
        float reach = Speed * MaxSeconds - 140f;
        Vector2 best = new Vector2(Mathf.Min(area.xMax - 140f, start.x + reach * 0.7f), Mathf.Clamp(start.y, area.yMin + 140f, area.yMax - 140f));
        for (int k = 0; k < 60; k++)
        {
            var p = new Vector2(
                Mathf.Lerp(area.center.x - area.width * 0.05f, area.xMax - 140f, (float)rng.NextDouble()),
                Mathf.Lerp(area.yMin + 140f, area.yMax - 140f, (float)rng.NextDouble()));
            float d = Vector2.Distance(p, start);
            if (d > 520f && d < reach) return p;
            if (d < reach) best = p;
        }
        return best;
    }
}
