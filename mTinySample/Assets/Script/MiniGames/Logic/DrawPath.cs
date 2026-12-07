using System.Collections.Generic;
using UnityEngine;

// Mini Games > Draw: the drawing blocks and the path mTiny drives for each.
// Coordinates are UI units with y pointing up; heading 90 = facing up.
// Turning right lowers the heading (clockwise).
public enum DrawBlock
{
    PenUp, PenDown, Circle, Line, Wave, Diagonal, Star, Hexagon, Square, TurnLeft, TurnRight,
    Rectangle, Parallelogram, Trapezoid,
    Start          // the start flag: every sequence begins with it, as in Missions
}

public struct DrawState
{
    public Vector2 position;
    public float heading;
    public bool penDown;

    public DrawState(Vector2 position, float heading, bool penDown)
    {
        this.position = position;
        this.heading = heading;
        this.penDown = penDown;
    }
}

// One small step of the drive: where mTiny is, which way it faces, and
// whether the pen draws on the way there
public struct DrawStep
{
    public Vector2 position;
    public float heading;
    public bool draws;
}

public static class DrawPath
{
    public const float Line = 170f, Diagonal = 200f, WaveLength = 240f, WaveHeight = 34f;
    public const float CircleRadius = 70f, SquareSide = 130f, HexagonSide = 80f, StarSide = 150f;
    public const float RectangleWide = 190f, RectangleTall = 110f, SlantedSide = 110f, TrapezoidBase = 200f;
    private const float StepLength = 5f, TurnStep = 6f;

    public static string Name(DrawBlock b)
    {
        switch (b)
        {
            case DrawBlock.PenUp: return "Pen up";
            case DrawBlock.PenDown: return "Pen down";
            case DrawBlock.TurnLeft: return "Turn left";
            case DrawBlock.TurnRight: return "Turn right";
            case DrawBlock.Start: return "Start";
            default: return b.ToString();
        }
    }

    // True for the blocks that move mTiny (and so draw, if the pen is down)
    public static bool Moves(DrawBlock b)
    {
        return b != DrawBlock.PenUp && b != DrawBlock.PenDown && b != DrawBlock.TurnLeft && b != DrawBlock.TurnRight &&
               b != DrawBlock.Start;
    }

    // As in Missions: the start flag goes first, once; only after it can
    // the other blocks be added
    public static bool HasStarted(IList<DrawBlock> program)
    {
        return program != null && program.Count > 0 && program[0] == DrawBlock.Start;
    }

    public static bool CanAdd(IList<DrawBlock> program, DrawBlock b)
    {
        bool started = HasStarted(program);
        return b == DrawBlock.Start ? !started : started;
    }

    // The steps for one block from a state; end holds the state afterwards
    public static List<DrawStep> Steps(DrawBlock block, DrawState start, out DrawState end)
    {
        var steps = new List<DrawStep>();
        Vector2 p = start.position;
        float h = start.heading;
        bool pen = start.penDown;

        void Forward(float d)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(d / StepLength));
            Vector2 dir = Dir(h);
            Vector2 from = p;
            for (int i = 1; i <= n; i++) steps.Add(new DrawStep { position = from + dir * (d * i / n), heading = h, draws = pen });
            p = from + dir * d;
        }

        void Turn(float a)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(Mathf.Abs(a) / TurnStep));
            float from = h;
            for (int i = 1; i <= n; i++) steps.Add(new DrawStep { position = p, heading = from + a * i / n, draws = false });
            h = from + a;
        }

        switch (block)
        {
            case DrawBlock.PenUp: pen = false; break;
            case DrawBlock.PenDown: pen = true; break;
            case DrawBlock.Line: Forward(Line); break;
            case DrawBlock.TurnLeft: Turn(90f); break;
            case DrawBlock.TurnRight: Turn(-90f); break;
            case DrawBlock.Diagonal: Turn(-45f); Forward(Diagonal); Turn(45f); break;
            case DrawBlock.Square: for (int k = 0; k < 4; k++) { Forward(SquareSide); Turn(-90f); } break;
            case DrawBlock.Hexagon: for (int k = 0; k < 6; k++) { Forward(HexagonSide); Turn(-60f); } break;
            case DrawBlock.Star: for (int k = 0; k < 5; k++) { Forward(StarSide); Turn(-144f); } break;
            case DrawBlock.Rectangle: for (int k = 0; k < 2; k++) { Forward(RectangleWide); Turn(-90f); Forward(RectangleTall); Turn(-90f); } break;
            case DrawBlock.Parallelogram: for (int k = 0; k < 2; k++) { Forward(RectangleWide); Turn(-120f); Forward(SlantedSide); Turn(-60f); } break;
            case DrawBlock.Trapezoid:
                // a long base, slanted sides and a short top (sides at 60 degrees)
                Forward(TrapezoidBase); Turn(-120f);
                Forward(SlantedSide); Turn(-60f);
                Forward(TrapezoidBase - SlantedSide); Turn(-60f);
                Forward(SlantedSide); Turn(-120f);
                break;

            case DrawBlock.Wave:
            {
                // Along the heading, swinging side to side; mTiny faces where it goes
                const int n = 60;
                Vector2 dir = Dir(h), side = new Vector2(-dir.y, dir.x), origin = p;
                Vector2 last = p;
                for (int i = 1; i <= n; i++)
                {
                    float s = WaveLength * i / n;
                    Vector2 q = origin + dir * s + side * (WaveHeight * Mathf.Sin(2f * Mathf.PI * s / WaveLength * 1.5f));
                    Vector2 d = q - last;
                    steps.Add(new DrawStep { position = q, heading = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, draws = pen });
                    last = q;
                }
                p = last;
                steps.Add(new DrawStep { position = p, heading = h, draws = false });
                break;
            }

            case DrawBlock.Circle:
            {
                // A full turn to the left, ending where it started
                const int n = 72;
                Vector2 centre = p + Dir(h + 90f) * CircleRadius;
                float a0 = Mathf.Atan2(p.y - centre.y, p.x - centre.x);
                for (int i = 1; i <= n; i++)
                {
                    float a = a0 + 2f * Mathf.PI * i / n;
                    steps.Add(new DrawStep
                    {
                        position = centre + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * CircleRadius,
                        heading = h + 360f * i / n,
                        draws = pen
                    });
                }
                p = steps[steps.Count - 1].position;
                break;
            }
        }

        end = new DrawState(p, Normalize(h), pen);
        return steps;
    }

    public static Vector2 Dir(float headingDegrees)
    {
        float r = headingDegrees * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(r), Mathf.Sin(r));
    }

    public static float Normalize(float h)
    {
        h %= 360f;
        return h < 0f ? h + 360f : h;
    }
}
